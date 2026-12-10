import * as pdfjsLib from "pdfjs-dist";

// pdf_viewer.mjs reads globalThis.pdfjsLib while it evaluates, so this module must be imported before it.
(globalThis as { pdfjsLib?: typeof pdfjsLib }).pdfjsLib = pdfjsLib;

const base = import.meta.url;
pdfjsLib.GlobalWorkerOptions.workerSrc = new URL("./pdf.worker.min.mjs", base).href;

export const assetUrls = {
  cMaps: new URL("./cmaps/", base).href,
  standardFonts: new URL("./standard_fonts/", base).href,
  wasm: new URL("./wasm/", base).href,
  icc: new URL("./iccs/", base).href,
  images: new URL("./images/", base).href,
  css: new URL("./pdf_viewer.css", base).href,
};

export { pdfjsLib };
