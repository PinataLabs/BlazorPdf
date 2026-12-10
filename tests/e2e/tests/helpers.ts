import { expect, type Locator, type Page } from "@playwright/test";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

export const samplePdf = fileURLToPath(new URL("../../../samples/BlazorPdf.Demo/wwwroot/files/sample.pdf", import.meta.url));
export const sampleBytes = (): Buffer => readFileSync(samplePdf);

export interface Viewer {
  root: Locator;
  button: (name: string) => Locator;
  pageInput: Locator;
  pageCount: Locator;
  percent: Locator;
  log: Locator;
  pages: Locator;
}

export async function openDemo(page: Page): Promise<Viewer> {
  const errors: string[] = [];
  page.on("pageerror", (error) => errors.push(error.message));
  await page.goto("/");
  const root = page.locator(".pdfv");
  await expect(root).toHaveAttribute("data-pdfv-state", "loaded");
  await expect(root.locator(".page").first()).toBeVisible();
  expect(errors, "no uncaught page errors").toEqual([]);
  return viewerOf(page);
}

export function viewerOf(page: Page): Viewer {
  const root = page.locator(".pdfv");
  return {
    root,
    button: (name) => root.getByRole("button", { name, exact: true }),
    pageInput: root.locator(".pdfv-page-input"),
    pageCount: root.locator(".pdfv-page-count"),
    percent: root.locator(".pdfv-zoom-percent"),
    log: page.getByTestId("event-log").locator("li"),
    pages: root.locator(".page"),
  };
}
