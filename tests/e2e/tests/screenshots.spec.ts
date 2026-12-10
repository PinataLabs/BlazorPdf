import { expect, test } from "@playwright/test";
import { openDemo } from "./helpers";

const dir = "screenshots";

test("screenshot: toolbar and document", async ({ page }) => {
  await openDemo(page);
  await page.waitForTimeout(500);
  await page.screenshot({ path: `${dir}/01-toolbar-and-document.png` });
});

test("screenshot: thumbnails open", async ({ page }) => {
  const viewer = await openDemo(page);
  await viewer.button("Show or hide thumbnails").click();
  await expect(viewer.root.locator(".pdfv-thumb")).toHaveCount(12);
  await page.evaluate(() => window.scrollTo(0, 0));
  await expect.poll(() => viewer.root.locator(".pdfv-thumb canvas").nth(5).evaluate((c: HTMLCanvasElement) => c.width)).toBeGreaterThan(100);
  await page.waitForTimeout(500);
  await page.screenshot({ path: `${dir}/02-thumbnails.png` });
});

test("screenshot: find with highlights", async ({ page }) => {
  const viewer = await openDemo(page);
  await viewer.button("Find in document").click();
  await viewer.root.locator(".pdfv-find-input").fill("pdfjs");
  await expect(viewer.root.locator(".pdfv-find-status")).toHaveText("1 of 12 matches");
  await page.waitForTimeout(500);
  await viewer.root.screenshot({ path: `${dir}/03-find.png` });
});

test.describe("dark", () => {
  test.use({ colorScheme: "dark" });

  test("screenshot: dark theme", async ({ page }) => {
    const viewer = await openDemo(page);
    await viewer.button("Show or hide thumbnails").click();
    await viewer.button("Find in document").click();
    await viewer.root.locator(".pdfv-find-input").fill("viewer");
    await expect(viewer.root.locator(".pdfv-find-status")).toContainText("matches");
    await expect(viewer.root).toHaveCSS("background-color", "rgb(26, 29, 35)");
    await page.waitForTimeout(700);
    await viewer.root.screenshot({ path: `${dir}/04-dark-viewer.png` });
    await page.evaluate(() => window.scrollTo(0, 0));
    await page.screenshot({ path: `${dir}/04-dark.png` });
  });
});

test("screenshot: narrow viewport", async ({ page }) => {
  await page.setViewportSize({ width: 420, height: 800 });
  const viewer = await openDemo(page);
  await viewer.root.scrollIntoViewIfNeeded();
  await page.waitForTimeout(500);
  await page.screenshot({ path: `${dir}/05-narrow.png`, fullPage: false });
});
