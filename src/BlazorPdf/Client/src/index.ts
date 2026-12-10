import { PdfViewerController } from "./controller";
import { assetUrls } from "./globals";
import type { DotNetCallbacks, ViewerOptions } from "./types";

declare const DotNet: { createJSObjectReference(value: object): unknown };

let stylesheet: Promise<void> | null = null;

function ensureStylesheet(): Promise<void> {
  stylesheet ??= new Promise((resolve) => {
    const link = document.createElement("link");
    link.rel = "stylesheet";
    link.href = assetUrls.css;
    link.addEventListener("load", () => resolve(), { once: true });
    link.addEventListener("error", () => resolve(), { once: true });
    document.head.append(link);
  });
  return stylesheet;
}

export async function create(root: HTMLElement, dotnet: DotNetCallbacks, options: ViewerOptions): Promise<unknown> {
  await ensureStylesheet();
  return DotNet.createJSObjectReference(new PdfViewerController(root, dotnet, options));
}
