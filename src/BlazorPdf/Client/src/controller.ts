import type { PDFDocumentLoadingTask, PDFDocumentProxy } from "pdfjs-dist";
import { assetUrls, pdfjsLib } from "./globals";
import { EventBus, PDFLinkService, PDFViewer } from "pdfjs-dist/web/pdf_viewer.mjs";
import { isNamedZoom, parseEnum, parsePage, parseRotation, parseSource, parseZoom } from "./convert";
import { defaultFileName, downloadDocument } from "./download";
import { Printer } from "./print";
import { ContainedFindController } from "./scroll";
import { ThumbnailStrip } from "./thumbnails";
import { ErrorKind, type DocumentInfo, type DotNetCallbacks, type LoadSource, type ViewerOptions } from "./types";

export interface FindOptions {
  caseSensitive: boolean;
  wholeWord: boolean;
  highlightAll: boolean;
  matchDiacritics: boolean;
}

const PASSWORD_NEEDED = 1;
const PASSWORD_INCORRECT = 2;

export class PdfViewerController {
  readonly #root: HTMLElement;
  readonly #dotnet: DotNetCallbacks;
  readonly #eventBus = new EventBus();
  readonly #linkService: PDFLinkService;
  readonly #findController: ContainedFindController;
  readonly #viewer: PDFViewer;
  readonly #thumbs: ThumbnailStrip;
  readonly #printer = new Printer();
  readonly #resizeObserver: ResizeObserver;
  readonly #abort = new AbortController();

  #disposed = false;
  #token = 0;
  #task: PDFDocumentLoadingTask | null = null;
  #doc: PDFDocumentProxy | null = null;
  #sourceUrl: string | null = null;
  #pendingInfo: DocumentInfo | null = null;
  #thumbsVisible = false;
  #thumbsBuilt = false;
  #resizeFrame = 0;
  #findState = 0;

  #page: number;
  #zoom: string;
  #rotation: number;
  #scrollMode: number;
  #spreadMode: number;

  constructor(root: HTMLElement, dotnet: DotNetCallbacks, options: ViewerOptions) {
    const container = root.querySelector<HTMLDivElement>('[data-pdfv="scroll"]');
    const viewer = root.querySelector<HTMLDivElement>('[data-pdfv="viewer"]');
    const sidebar = root.querySelector<HTMLElement>('[data-pdfv="sidebar"]');
    if (!container || !viewer || !sidebar) throw new Error("Viewer root is missing its scroll, viewer or sidebar element.");

    this.#root = root;
    this.#dotnet = dotnet;
    this.#page = parsePage(options.page);
    this.#zoom = parseZoom(options.zoom);
    this.#rotation = parseRotation(options.rotation);
    this.#scrollMode = parseEnum(options.scrollMode, 3, "scroll mode");
    this.#spreadMode = parseEnum(options.spreadMode, 2, "spread mode");

    this.#linkService = new PDFLinkService({ eventBus: this.#eventBus });
    this.#findController = new ContainedFindController({ linkService: this.#linkService, eventBus: this.#eventBus }, container);
    this.#viewer = new PDFViewer({
      container,
      viewer,
      eventBus: this.#eventBus,
      linkService: this.#linkService,
      findController: this.#findController,
      imageResourcesPath: assetUrls.images,
    });
    this.#linkService.setViewer(this.#viewer);
    this.#thumbs = new ThumbnailStrip(sidebar, (page) => this.setPage(page));

    this.#wireEvents();

    this.#resizeObserver = new ResizeObserver(() => this.#onResize());
    this.#resizeObserver.observe(container);
    root.addEventListener("keydown", (event) => this.#onKeyDown(event), { signal: this.#abort.signal });
  }

  async load(source: unknown, password?: string | null): Promise<void> {
    this.#assertAlive();
    const parsed: LoadSource = parseSource(source);
    const token = ++this.#token;
    await this.#release();
    if (token !== this.#token) return;

    const task = pdfjsLib.getDocument({
      ..."url" in parsed ? { url: parsed.url } : { data: parsed.data },
      password: password ?? undefined,
      cMapUrl: assetUrls.cMaps,
      cMapPacked: true,
      standardFontDataUrl: assetUrls.standardFonts,
      wasmUrl: assetUrls.wasm,
      iccUrl: assetUrls.icc,
    });
    this.#task = task;
    task.onProgress = ({ loaded, total }: { loaded: number; total: number }) => {
      if (token === this.#token) void this.#notify("OnProgress", loaded, total);
    };

    let doc: PDFDocumentProxy;
    try {
      doc = await task.promise;
    } catch (error) {
      if (token === this.#token) await this.#reportError(error);
      return;
    }
    if (token !== this.#token) return;

    const info = await this.#readInfo(doc, "data" in parsed ? parsed.data.byteLength : undefined);
    if (token !== this.#token) return;

    this.#doc = doc;
    this.#sourceUrl = "url" in parsed ? parsed.url : null;
    this.#pendingInfo = info;
    this.#linkService.setDocument(doc, null);
    this.#viewer.setDocument(doc);
    if (this.#thumbsVisible) this.#buildThumbs();
  }

  setPage(page: number): void {
    this.#page = parsePage(page);
    if (this.#viewer.pdfDocument) this.#viewer.currentPageNumber = Math.min(this.#page, this.#viewer.pagesCount);
  }

  setZoom(value: string): void {
    this.#zoom = parseZoom(value);
    if (this.#viewer.pdfDocument) this.#viewer.currentScaleValue = this.#zoom;
  }

  setRotation(degrees: number): void {
    this.#rotation = parseRotation(degrees);
    if (this.#viewer.pdfDocument) this.#viewer.pagesRotation = this.#rotation;
  }

  setScrollMode(mode: number): void {
    this.#scrollMode = parseEnum(mode, 3, "scroll mode");
    if (this.#viewer.pdfDocument) this.#viewer.scrollMode = this.#scrollMode;
  }

  setSpreadMode(mode: number): void {
    this.#spreadMode = parseEnum(mode, 2, "spread mode");
    if (this.#viewer.pdfDocument) this.#viewer.spreadMode = this.#spreadMode;
  }

  find(query: string, options: FindOptions, again = false, previous = false): void {
    if (typeof query !== "string" || query === "") {
      this.clearFind();
      return;
    }
    this.#eventBus.dispatch("find", {
      source: this,
      type: again ? "again" : "",
      query,
      caseSensitive: options.caseSensitive,
      entireWord: options.wholeWord,
      highlightAll: options.highlightAll,
      matchDiacritics: options.matchDiacritics,
      findPrevious: previous,
    });
  }

  clearFind(): void {
    this.#eventBus.dispatch("findbarclose", { source: this });
  }

  async print(): Promise<void> {
    const doc = this.#requireDocument();
    await this.#printer.print(doc, this.#viewer.pagesRotation);
  }

  async download(fileName?: string | null): Promise<void> {
    const doc = this.#requireDocument();
    await downloadDocument(doc, fileName || defaultFileName(this.#sourceUrl));
  }

  async toggleFullscreen(): Promise<void> {
    if (document.fullscreenElement === this.#root) await document.exitFullscreen();
    else await this.#root.requestFullscreen();
  }

  setThumbnailsVisible(visible: boolean): void {
    this.#thumbsVisible = visible;
    if (visible && this.#doc && !this.#thumbsBuilt) this.#buildThumbs();
  }

  async dispose(): Promise<void> {
    if (this.#disposed) return;
    this.#disposed = true;
    this.#token++;
    this.#abort.abort();
    this.#resizeObserver.disconnect();
    cancelAnimationFrame(this.#resizeFrame);
    this.#printer.dispose();
    this.#thumbs.clear();
    await this.#release();
    this.#viewer.setDocument(null);
    this.#linkService.setDocument(null);
  }

  #wireEvents(): void {
    const bus = this.#eventBus;
    bus.on("pagesinit", () => {
      const doc = this.#doc;
      if (!doc || this.#viewer.pdfDocument !== doc) return;
      const info = this.#pendingInfo;
      this.#pendingInfo = null;
      if (info) void this.#notify("OnDocumentLoaded", info);
      this.#viewer.scrollMode = this.#scrollMode;
      this.#viewer.spreadMode = this.#spreadMode;
      this.#viewer.currentScaleValue = this.#zoom;
      this.#viewer.pagesRotation = this.#rotation;
      this.#viewer.currentPageNumber = Math.min(this.#page, this.#viewer.pagesCount);
    });
    bus.on("pagechanging", ({ pageNumber, previous }: { pageNumber: number; previous: number }) => {
      this.#page = pageNumber;
      this.#thumbs.setCurrent(pageNumber);
      void this.#notify("OnPageChanged", pageNumber, previous, this.#viewer.pagesCount);
    });
    bus.on("scalechanging", ({ scale, presetValue }: { scale: number; presetValue?: string }) => {
      void this.#notify("OnScaleChanged", scale, presetValue ?? null);
    });
    bus.on("rotationchanging", ({ pagesRotation }: { pagesRotation: number }) => {
      this.#rotation = pagesRotation;
      this.#thumbs.setRotation(pagesRotation);
      void this.#notify("OnRotationChanged", pagesRotation);
    });
    bus.on("updatefindcontrolstate", ({ state, matchesCount, rawQuery }: FindControlState) => {
      this.#findState = state;
      this.#emitFind(rawQuery, matchesCount);
    });
    bus.on("updatefindmatchescount", ({ matchesCount }: FindControlState) => {
      this.#emitFind(null, matchesCount);
    });
  }

  #emitFind(query: string | null, counts: { current: number; total: number }): void {
    void this.#notify("OnFindResult", query, this.#findState, counts.current, counts.total);
  }

  #onKeyDown(event: KeyboardEvent): void {
    if (!(event.ctrlKey || event.metaKey) || event.altKey) return;
    let shortcut: string | null = null;
    let group: string | null = null;
    if (event.key === "f") [shortcut, group] = ["find", "find"];
    else if (event.key === "+" || event.key === "=") [shortcut, group] = ["zoomIn", "zoom"];
    else if (event.key === "-") [shortcut, group] = ["zoomOut", "zoom"];
    else if (event.key === "0") [shortcut, group] = ["zoomReset", "zoom"];
    if (!shortcut || !group) return;
    const enabled = (this.#root.dataset["pdfvShortcuts"] ?? "").split(" ");
    if (!enabled.includes(group)) return;
    event.preventDefault();
    void this.#notify("OnShortcut", shortcut);
  }

  #onResize(): void {
    cancelAnimationFrame(this.#resizeFrame);
    this.#resizeFrame = requestAnimationFrame(() => {
      if (this.#disposed || !this.#viewer.pdfDocument) return;
      if (isNamedZoom(this.#zoom) && this.#zoom !== "page-actual") this.#viewer.currentScaleValue = this.#zoom;
      this.#viewer.update();
    });
  }

  #buildThumbs(): void {
    const doc = this.#doc;
    if (!doc) return;
    this.#thumbsBuilt = true;
    void this.#thumbs.setDocument(doc, this.#viewer.pagesRotation).then(() => this.#thumbs.setCurrent(this.#viewer.currentPageNumber));
  }

  async #release(): Promise<void> {
    const task = this.#task;
    this.#task = null;
    this.#doc = null;
    this.#sourceUrl = null;
    this.#pendingInfo = null;
    this.#thumbsBuilt = false;
    this.#thumbs.clear();
    if (this.#viewer.pdfDocument) this.#viewer.setDocument(null);
    await task?.destroy().catch(() => undefined);
  }

  async #readInfo(doc: PDFDocumentProxy, dataLength: number | undefined): Promise<DocumentInfo> {
    const { info, contentLength } = (await doc.getMetadata()) as {
      info: Record<string, unknown>;
      contentLength?: number;
    };
    const text = (key: string): string | undefined => {
      const value = info[key];
      return typeof value === "string" && value !== "" ? value : undefined;
    };
    return {
      pageCount: doc.numPages,
      title: text("Title"),
      author: text("Author"),
      subject: text("Subject"),
      keywords: text("Keywords"),
      creator: text("Creator"),
      producer: text("Producer"),
      creationDate: toIsoDate(text("CreationDate")),
      modificationDate: toIsoDate(text("ModDate")),
      pdfVersion: text("PDFFormatVersion"),
      fileSizeBytes: contentLength ?? dataLength,
    };
  }

  async #reportError(error: unknown): Promise<void> {
    const named = error as { name?: string; code?: number; message?: string };
    let kind: number = ErrorKind.LoadFailed;
    if (named.name === "PasswordException") {
      kind = named.code === PASSWORD_INCORRECT ? ErrorKind.InvalidPassword : named.code === PASSWORD_NEEDED ? ErrorKind.PasswordRequired : ErrorKind.Unknown;
    } else if (!named.name || named.name === "Error") {
      kind = ErrorKind.Unknown;
    }
    await this.#notify("OnError", kind, named.message ?? String(error));
  }

  #requireDocument(): PDFDocumentProxy {
    this.#assertAlive();
    if (!this.#doc) throw new Error("No document is loaded.");
    return this.#doc;
  }

  #assertAlive(): void {
    if (this.#disposed) throw new Error("The viewer is disposed.");
  }

  async #notify(method: string, ...args: unknown[]): Promise<void> {
    if (this.#disposed) return;
    try {
      await this.#dotnet.invokeMethodAsync(method, ...args);
    } catch (error) {
      if (!this.#disposed) console.error(`BlazorPdf: ${method} callback failed`, error);
    }
  }
}

interface FindControlState {
  state: number;
  rawQuery: string | null;
  matchesCount: { current: number; total: number };
}

function toIsoDate(raw: string | undefined): string | undefined {
  if (!raw) return undefined;
  const date = pdfjsLib.PDFDateString.toDateObject(raw);
  return date ? date.toISOString() : raw;
}
