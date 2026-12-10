import type { PDFDocumentProxy } from "pdfjs-dist";

const PRINT_DPI = 150;
const CSS_DPI = 96;

export class Printer {
  #cleanup: (() => void) | null = null;

  async print(doc: PDFDocumentProxy, rotation: number): Promise<void> {
    this.dispose();
    const urls: string[] = [];
    const frame = document.createElement("iframe");
    frame.setAttribute("aria-hidden", "true");
    frame.style.cssText = "position:fixed;width:0;height:0;border:0;visibility:hidden";
    let cleaned = false;
    const cleanup = () => {
      if (cleaned) return;
      cleaned = true;
      frame.remove();
      for (const url of urls) URL.revokeObjectURL(url);
      this.#cleanup = null;
    };
    this.#cleanup = cleanup;
    document.body.append(frame);

    try {
      const images: string[] = [];
      for (let number = 1; number <= doc.numPages; number++) {
        const page = await doc.getPage(number);
        const viewport = page.getViewport({ scale: PRINT_DPI / 72, rotation: (page.rotate + rotation) % 360 });
        const canvas = document.createElement("canvas");
        canvas.width = Math.floor(viewport.width);
        canvas.height = Math.floor(viewport.height);
        await page.render({ canvas, viewport }).promise;
        const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, "image/png"));
        canvas.width = canvas.height = 0;
        page.cleanup();
        if (cleaned) return;
        if (blob) {
          const url = URL.createObjectURL(blob);
          urls.push(url);
          images.push(`<img src="${url}" style="width:${(viewport.width * CSS_DPI) / PRINT_DPI}px">`);
        }
      }

      const first = await doc.getPage(1);
      const size = first.getViewport({ scale: 1, rotation: (first.rotate + rotation) % 360 });
      const win = frame.contentWindow;
      if (!win) return;
      win.document.open();
      win.document.write(
        `<!doctype html><html><head><style>@page{size:${size.width}pt ${size.height}pt;margin:0}` +
          `html,body{margin:0;padding:0}img{display:block;page-break-after:always;break-after:page}` +
          `img:last-child{page-break-after:auto;break-after:auto}</style></head><body>${images.join("")}</body></html>`,
      );
      win.document.close();
      await Promise.all(
        [...win.document.images].map((img) => new Promise((resolve) => (img.decode().then(resolve, resolve)))),
      );
      if (cleaned) return;
      win.addEventListener("afterprint", cleanup, { once: true });
      win.focus();
      win.print();
    } catch (error) {
      cleanup();
      throw error;
    }
  }

  dispose(): void {
    this.#cleanup?.();
  }
}
