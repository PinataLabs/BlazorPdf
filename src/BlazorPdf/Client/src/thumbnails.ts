import type { PDFDocumentProxy, RenderTask } from "pdfjs-dist";
import { scrollWithin } from "./scroll";

const THUMB_WIDTH = 120;

interface Thumb {
  readonly element: HTMLButtonElement;
  readonly canvas: HTMLCanvasElement;
  rendered: boolean;
  task: RenderTask | null;
}

export class ThumbnailStrip {
  readonly #host: HTMLElement;
  readonly #goTo: (page: number) => void;
  readonly #observer: IntersectionObserver;
  #doc: PDFDocumentProxy | null = null;
  #thumbs: Thumb[] = [];
  #rotation = 0;
  #current = 0;
  #generation = 0;

  constructor(host: HTMLElement, goTo: (page: number) => void) {
    this.#host = host;
    this.#goTo = goTo;
    this.#observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) void this.#render(Number((entry.target as HTMLElement).dataset.page) - 1);
        }
      },
      { root: host, rootMargin: "200px 0px" },
    );
  }

  async setDocument(doc: PDFDocumentProxy, rotation: number): Promise<void> {
    this.clear();
    const generation = this.#generation;
    this.#doc = doc;
    this.#rotation = rotation;
    const first = await doc.getPage(1);
    if (generation !== this.#generation) return;
    const aspect = this.#aspect(first.getViewport({ scale: 1 }));
    const fragment = document.createDocumentFragment();
    for (let page = 1; page <= doc.numPages; page++) {
      const thumb = this.#createThumb(page, aspect);
      this.#thumbs.push(thumb);
      fragment.append(thumb.element);
    }
    this.#host.append(fragment);
    for (const thumb of this.#thumbs) this.#observer.observe(thumb.element);
    this.setCurrent(this.#current || 1);
  }

  setRotation(rotation: number): void {
    this.#rotation = rotation;
    for (const thumb of this.#thumbs) {
      thumb.task?.cancel();
      thumb.task = null;
      thumb.rendered = false;
      thumb.canvas.width = 0;
    }
    this.#observer.disconnect();
    for (const thumb of this.#thumbs) this.#observer.observe(thumb.element);
  }

  setCurrent(page: number): void {
    this.#current = page;
    for (const [index, thumb] of this.#thumbs.entries()) {
      const isCurrent = index === page - 1;
      thumb.element.classList.toggle("pdfv-thumb--current", isCurrent);
      if (isCurrent) {
        thumb.element.setAttribute("aria-current", "page");
        scrollWithin(this.#host, thumb.element, { block: "nearest" });
      } else {
        thumb.element.removeAttribute("aria-current");
      }
    }
  }

  clear(): void {
    this.#generation++;
    this.#observer.disconnect();
    for (const thumb of this.#thumbs) thumb.task?.cancel();
    this.#thumbs = [];
    this.#doc = null;
    this.#host.replaceChildren();
  }

  #aspect(viewport: { width: number; height: number }): number {
    return this.#rotation % 180 === 0 ? viewport.height / viewport.width : viewport.width / viewport.height;
  }

  #createThumb(page: number, aspect: number): Thumb {
    const element = document.createElement("button");
    element.type = "button";
    element.className = "pdfv-thumb";
    element.dataset.page = String(page);
    element.setAttribute("aria-label", `Page ${page}`);
    element.style.setProperty("--pdfv-thumb-aspect", String(aspect));
    const canvas = document.createElement("canvas");
    canvas.className = "pdfv-thumb-canvas";
    const label = document.createElement("span");
    label.className = "pdfv-thumb-label";
    label.textContent = String(page);
    element.append(canvas, label);
    element.addEventListener("click", () => this.#goTo(page));
    return { element, canvas, rendered: false, task: null };
  }

  async #render(index: number): Promise<void> {
    const doc = this.#doc;
    const thumb = this.#thumbs[index];
    if (!doc || !thumb || thumb.rendered) return;
    thumb.rendered = true;
    const generation = this.#generation;
    try {
      const page = await doc.getPage(index + 1);
      if (generation !== this.#generation || this.#thumbs[index] !== thumb) return;
      const rotation = (page.rotate + this.#rotation) % 360;
      const base = page.getViewport({ scale: 1, rotation });
      const ratio = window.devicePixelRatio || 1;
      const viewport = page.getViewport({ scale: (THUMB_WIDTH * ratio) / base.width, rotation });
      thumb.element.style.setProperty("--pdfv-thumb-aspect", String(base.height / base.width));
      thumb.canvas.width = Math.floor(viewport.width);
      thumb.canvas.height = Math.floor(viewport.height);
      thumb.task = page.render({ canvas: thumb.canvas, viewport });
      await thumb.task.promise;
    } catch (error) {
      if ((error as { name?: string }).name !== "RenderingCancelledException") thumb.rendered = false;
    }
  }
}
