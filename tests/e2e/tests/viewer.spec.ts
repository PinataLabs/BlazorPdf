import { expect, test, type Page } from "@playwright/test";
import { openDemo, sampleBytes, viewerOf } from "./helpers";

test("shows the page count after the document loads", async ({ page }) => {
  const viewer = await openDemo(page);

  await expect(viewer.pageCount).toHaveText("12");
  await expect(viewer.pageInput).toHaveValue("1");
  const loaded = viewer.log.filter({ hasText: "Loaded: 12 pages" });
  await expect(loaded).toHaveCount(1);
  await expect(loaded).toContainText('title "BlazorPdf sample"');
  await expect(viewer.log.last(), "OnLoaded is the first event").toContainText("Loaded: 12 pages");
});

test("next page updates the page box and raises OnPageChanged", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.button("Next page").click();

  await expect(viewer.pageInput).toHaveValue("2");
  await expect(page.getByTestId("page-readout")).toHaveText("2");
  await expect(viewer.log.first()).toHaveText("PageChanged: 1 to 2 of 12");
  const second = viewer.root.locator('.page[data-page-number="2"]');
  const scroll = viewer.root.locator("[data-pdfv=scroll]");
  const [pageBox, scrollBox] = await Promise.all([second.boundingBox(), scroll.boundingBox()]);
  expect(pageBox!.y, "page 2 sits at the top of the scroll area").toBeLessThan(scrollBox!.y + 60);

  await viewer.button("Previous page").click();
  await expect(viewer.pageInput).toHaveValue("1");
  await viewer.button("Last page").click();
  await expect(viewer.pageInput).toHaveValue("12");
  await expect(viewer.button("Next page")).toBeDisabled();
});

test("typing a page number and the Page parameter both move the document", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.pageInput.fill("7");
  await viewer.pageInput.press("Enter");
  await expect(page.getByTestId("page-readout")).toHaveText("7");

  await page.getByTestId("go-to-5").click();
  await expect(viewer.pageInput).toHaveValue("5");

  await page.getByTestId("page-bound").fill("3");
  await page.getByTestId("page-bound").press("Tab");
  await expect(viewer.pageInput).toHaveValue("3");
});

test("scrolling the container changes the current page", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.root.locator("[data-pdfv=scroll]").evaluate((element) => element.scrollTo({ top: element.scrollHeight }));

  await expect(viewer.pageInput).toHaveValue("12");
});

test("zoom in raises the percent and zoom out lowers it", async ({ page }) => {
  const viewer = await openDemo(page);
  await viewer.root.locator(".pdfv-zoom-select").selectOption("page-actual");
  await expect(viewer.percent).toHaveText("100%");

  await viewer.button("Zoom in").click();
  await expect(viewer.percent).toHaveText("125%");
  await expect(viewer.log.first()).toContainText("ZoomChanged: 125% (1.25)");
  await expect(page.getByTestId("zoom-readout")).toHaveText("1.25");

  await viewer.button("Zoom out").click();
  await viewer.button("Zoom out").click();
  await expect(viewer.percent).toHaveText("75%");
});

test("the zoom select and the Zoom parameter set named modes", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.root.locator(".pdfv-zoom-select").selectOption("page-fit");
  await expect(page.getByTestId("zoom-readout")).toHaveText("page-fit");
  const page1 = viewer.pages.first();
  const scrollBox = (await viewer.root.locator("[data-pdfv=scroll]").boundingBox())!;
  const fitted = (await page1.boundingBox())!;
  expect(fitted.height, "page fit keeps the whole page inside the viewport").toBeLessThanOrEqual(scrollBox.height);

  await page.getByTestId("zoom-200").click();
  await expect(viewer.percent).toHaveText("200%");
});

test("find reports matches, highlights them and steps with Enter", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.button("Find in document").click();
  const input = viewer.root.locator(".pdfv-find-input");
  await expect(input).toBeFocused();
  await input.fill("pdfjs");

  const status = viewer.root.locator(".pdfv-find-status");
  await expect(status).toHaveText("1 of 12 matches");
  await expect(viewer.log.first()).toContainText('FindResult: "pdfjs" Found 1/12');
  await expect(viewer.root.locator(".textLayer .highlight").first()).toBeVisible();

  await input.press("Enter");
  await expect(status).toHaveText("2 of 12 matches");
  await expect(viewer.pageInput).toHaveValue("2");

  await input.press("Shift+Enter");
  await expect(status).toHaveText("1 of 12 matches");

  await input.fill("zzzqqq");
  await expect(status).toHaveText("Phrase not found");

  await input.press("Escape");
  await expect(viewer.root.locator(".pdfv-findbar")).toHaveCount(0);
});

test("find honours the match case option", async ({ page }) => {
  const viewer = await openDemo(page);
  await viewer.button("Find in document").click();
  const input = viewer.root.locator(".pdfv-find-input");
  await input.fill("BLAZORPDF");
  await expect(viewer.root.locator(".pdfv-find-status")).toContainText("matches");

  await viewer.root.getByLabel("Match case").check();

  await expect(viewer.root.locator(".pdfv-find-status")).toHaveText("Phrase not found");
});

test("Ctrl+F in the viewer opens the find bar instead of the browser's", async ({ page }) => {
  const viewer = await openDemo(page);

  await viewer.root.locator("[data-pdfv=scroll]").focus();
  await page.keyboard.press("Control+f");

  await expect(viewer.root.locator(".pdfv-find-input")).toBeFocused();
});

test("the thumbnails toggle shows one thumbnail per page and clicking one navigates", async ({ page }) => {
  const viewer = await openDemo(page);
  const thumbs = viewer.root.locator(".pdfv-thumb");
  await expect(thumbs).toHaveCount(0);

  await viewer.button("Show or hide thumbnails").click();

  await expect(thumbs).toHaveCount(12);
  await expect(page.getByTestId("thumbs-readout")).toHaveText("open");
  await expect.poll(() => thumbs.first().locator("canvas").evaluate((c: HTMLCanvasElement) => c.width), "first thumbnail is drawn").toBeGreaterThan(100);
  await expect(thumbs.first()).toHaveClass(/pdfv-thumb--current/);

  await thumbs.nth(3).click();
  await expect(viewer.pageInput).toHaveValue("4");
  await expect(thumbs.nth(3)).toHaveClass(/pdfv-thumb--current/);

  await viewer.button("Show or hide thumbnails").click();
  await expect(viewer.root.locator(".pdfv-sidebar")).toBeHidden();
});

test("rotating turns every page and reports the rotation", async ({ page }) => {
  const viewer = await openDemo(page);
  const first = viewer.pages.first();
  const before = (await first.boundingBox())!;
  expect(before.height).toBeGreaterThan(before.width);

  await viewer.button("Rotate clockwise").click();

  await expect(page.getByTestId("rotation-readout")).toHaveText("90");
  await expect.poll(async () => {
    const box = (await first.boundingBox())!;
    return box.width > box.height;
  }, "page 1 is now landscape").toBe(true);

  await viewer.button("Rotate counter-clockwise").click();
  await viewer.button("Rotate counter-clockwise").click();
  await expect(page.getByTestId("rotation-readout")).toHaveText("270");
});

test("download saves the original PDF with the requested name", async ({ page }) => {
  const viewer = await openDemo(page);

  const [download] = await Promise.all([page.waitForEvent("download"), viewer.button("Download").click()]);

  expect(download.suggestedFilename()).toBe("demo.pdf");
  const path = await download.path();
  const { readFileSync } = await import("node:fs");
  const saved = readFileSync(path);
  expect(saved.subarray(0, 5).toString("latin1")).toBe("%PDF-");
  expect(saved.equals(sampleBytes())).toBe(true);
});

test("print renders every page into a hidden frame and calls print", async ({ page }) => {
  await page.addInitScript(() => {
    (window as unknown as { __print: object }).__print = {};
    const observer = new MutationObserver((records) => {
      for (const node of records.flatMap((r) => [...r.addedNodes])) {
        if (node instanceof HTMLIFrameElement) {
          const poll = setInterval(() => {
            const images = node.contentDocument?.images.length ?? 0;
            if (images > 0) {
              (window as unknown as { __print: object }).__print = { images, size: node.contentDocument!.querySelector("style")!.textContent };
              clearInterval(poll);
            }
          }, 20);
        }
      }
    });
    document.addEventListener("DOMContentLoaded", () => observer.observe(document.body, { childList: true }));
  });
  const viewer = await openDemo(page);

  await viewer.button("Print").click();

  await expect.poll(() => page.evaluate(() => (window as unknown as { __print: { images?: number } }).__print.images), { timeout: 30_000 }).toBe(12);
});

test("toolbar flags hide and show their controls", async ({ page }) => {
  const viewer = await openDemo(page);
  await expect(viewer.button("Print")).toBeVisible();

  await page.getByTestId("flag-Print").uncheck();
  await expect(viewer.button("Print")).toHaveCount(0);
  await expect(viewer.button("Download")).toBeVisible();

  await page.getByTestId("flag-Find").uncheck();
  await page.getByTestId("flag-Rotate").uncheck();
  await page.getByTestId("flag-ZoomSelect").uncheck();
  await expect(viewer.button("Find in document")).toHaveCount(0);
  await expect(viewer.button("Rotate clockwise")).toHaveCount(0);
  await expect(viewer.root.locator(".pdfv-zoom-select")).toHaveCount(0);
  await expect(viewer.button("Zoom in")).toBeVisible();

  for (const flag of ["Thumbnails", "Navigation", "FirstLast", "PageNumber", "Zoom", "Download", "Fullscreen"]) {
    await page.getByTestId(`flag-${flag}`).uncheck();
  }
  await expect(viewer.root.locator(".pdfv-toolbar")).toHaveCount(0);

  await page.getByTestId("flag-Print").check();
  await expect(viewer.button("Print")).toBeVisible();
});

test("a file that is not a PDF shows an error and raises OnError", async ({ page }) => {
  const viewer = await openDemo(page);

  await page.getByTestId("url").selectOption("files/broken.pdf");

  await expect(viewer.root).toHaveAttribute("data-pdfv-state", "failed");
  await expect(viewer.root.getByRole("alert")).toContainText("could not be loaded");
  await expect(viewer.log.first()).toContainText("Error: LoadFailed");

  await page.getByTestId("url").selectOption("files/short.pdf");
  await expect(viewer.root).toHaveAttribute("data-pdfv-state", "loaded");
  await expect(viewer.pageCount).toHaveText("2");
});

test("loading another document replaces the first and bytes load too", async ({ page }) => {
  const viewer = await openDemo(page);

  await page.getByTestId("url").selectOption("files/short.pdf");
  await expect(viewer.pageCount).toHaveText("2");
  await expect(viewer.pages).toHaveCount(2);

  await page.getByTestId("url").selectOption("files/sample.pdf");
  await expect(viewer.pageCount).toHaveText("12");
  await expect(viewer.pages).toHaveCount(12);

  await page.getByTestId("load-bytes").click();
  await expect(viewer.pageCount).toHaveText("2");
  await expect(viewer.pages).toHaveCount(2);
});

test("rapid document switches end on the last choice", async ({ page }) => {
  const viewer = await openDemo(page);
  const select = page.getByTestId("url");

  for (let i = 0; i < 4; i++) {
    await select.selectOption("files/short.pdf");
    await select.selectOption("files/sample.pdf");
  }
  await select.selectOption("files/short.pdf");

  await expect(viewer.pageCount).toHaveText("2");
  await expect(viewer.pages).toHaveCount(2);
});

test("a fit-to-width view follows the container size", async ({ page }) => {
  const viewer = await openDemo(page);
  const widthOf = async () => (await viewer.pages.first().boundingBox())!.width;
  const wide = await widthOf();

  await page.setViewportSize({ width: 900, height: 900 });

  await expect.poll(widthOf).toBeLessThan(wide);
  const scroll = (await viewer.root.locator("[data-pdfv=scroll]").boundingBox())!;
  expect(await widthOf()).toBeLessThanOrEqual(scroll.width);
});

test("scroll, spread and theme parameters reach the viewer", async ({ page }) => {
  const viewer = await openDemo(page);

  await page.getByTestId("scroll-mode").selectOption("Horizontal");
  await expect(viewer.root.locator(".pdfViewer")).toHaveClass(/scrollHorizontal/);

  await page.getByTestId("scroll-mode").selectOption("Vertical");
  await page.getByTestId("spread-mode").selectOption("Odd");
  await expect(viewer.root.locator(".pdfViewer .spread").first()).toBeVisible();

  await page.getByTestId("theme").selectOption("Dark");
  await expect(viewer.root).toHaveAttribute("data-theme", "dark");
  await expect(viewer.root.locator(".pdfv-toolbar")).toHaveCSS("background-color", "rgb(37, 41, 50)");
});

test("the viewer is released when the page navigates away", async ({ page }) => {
  await openDemo(page);
  const errors: string[] = [];
  page.on("pageerror", (error) => errors.push(error.message));

  await page.goto("about:blank");
  await page.goBack();
  await viewerOf(page).root.waitFor();

  expect(errors).toEqual([]);
});

test("browser find stays available when the Find flag is off", async ({ page }) => {
  const viewer = await openDemo(page);
  await page.getByTestId("flag-Find").uncheck();
  await expect(viewer.root).toHaveAttribute("data-pdfv-shortcuts", "zoom");

  const prevented = await viewer.root.locator("[data-pdfv=scroll]").evaluate((element) => {
    const event = new KeyboardEvent("keydown", { key: "f", ctrlKey: true, bubbles: true, cancelable: true });
    element.dispatchEvent(event);
    return event.defaultPrevented;
  });

  expect(prevented, "Ctrl+F is left to the browser").toBe(false);
  await expect(viewer.root.locator(".pdfv-findbar")).toHaveCount(0);
});

async function makeHostPageScrollable(page: Page): Promise<void> {
  await page.evaluate(() => {
    document.body.insertAdjacentHTML("beforeend", '<div data-testid="host-spacer" style="height: 3000px"></div>');
    window.scrollTo(0, 0);
  });
}

test("find scrolls the viewer to each match without scrolling the host page", async ({ page }) => {
  const viewer = await openDemo(page);
  await makeHostPageScrollable(page);
  const scroll = viewer.root.locator('[data-pdfv="scroll"]');

  await viewer.button("Find in document").click();
  const input = viewer.root.locator(".pdfv-find-input");
  await input.fill("pdfjs");
  await expect(viewer.root.locator(".pdfv-find-status")).toHaveText("1 of 12 matches");
  for (let match = 2; match <= 5; match++) {
    await input.press("Enter");
    await expect(viewer.root.locator(".pdfv-find-status")).toHaveText(`${match} of 12 matches`);
  }

  await expect(viewer.pageInput).toHaveValue("5");
  const selectedInView = () =>
    scroll.evaluate((el) => {
      const match = el.querySelector(".highlight.selected");
      if (!match) return false;
      const view = el.getBoundingClientRect();
      const box = match.getBoundingClientRect();
      return box.top >= view.top - 1 && box.bottom <= view.bottom + 1 && box.left >= view.left - 1 && box.right <= view.right + 1;
    });
  await expect.poll(selectedInView, "the selected match is inside the viewer's visible area").toBe(true);
  expect(await page.evaluate(() => window.scrollY), "the host page did not scroll").toBe(0);
});

test("the current thumbnail stays in view without scrolling the host page", async ({ page }) => {
  const viewer = await openDemo(page);
  await viewer.button("Show or hide thumbnails").click();
  await expect(viewer.root.locator(".pdfv-thumb")).toHaveCount(12);
  await makeHostPageScrollable(page);
  await page.setViewportSize({ width: 1280, height: 500 });

  await viewer.pageInput.fill("12");
  await viewer.pageInput.press("Enter");

  const sidebar = viewer.root.locator('[data-pdfv="sidebar"]');
  await expect(viewer.root.locator(".pdfv-thumb").last()).toHaveClass(/pdfv-thumb--current/);
  await expect.poll(() => sidebar.evaluate((el) => el.scrollTop), "the strip scrolled to the last thumbnail").toBeGreaterThan(0);
  expect(await page.evaluate(() => window.scrollY), "the host page did not scroll").toBe(0);
});
