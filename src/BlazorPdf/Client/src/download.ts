import type { PDFDocumentProxy } from "pdfjs-dist";

export function defaultFileName(url: string | null): string {
  if (url) {
    try {
      const segment = new URL(url, document.baseURI).pathname.split("/").filter(Boolean).pop();
      if (segment) return decodeURIComponent(segment);
    } catch {
      // fall through to the default name
    }
  }
  return "document.pdf";
}

export async function downloadDocument(doc: PDFDocumentProxy, fileName: string): Promise<void> {
  const bytes = await doc.getData();
  const href = URL.createObjectURL(new Blob([bytes as BlobPart], { type: "application/pdf" }));
  const anchor = document.createElement("a");
  anchor.href = href;
  anchor.download = fileName;
  anchor.hidden = true;
  document.body.append(anchor);
  anchor.click();
  anchor.remove();
  setTimeout(() => URL.revokeObjectURL(href), 10_000);
}
