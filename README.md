<p align="center">
  <img src="assets/logo.jpg" alt="A rainbow piñata wizard conjuring the Blazor logo over a book titled Blazor PDF Viewer" width="400">
</p>

# BlazorPdf

A PDF viewer component for Blazor. It wraps [Mozilla pdf.js](https://mozilla.github.io/pdf.js/) and ships as the NuGet package `PinataLabs.BlazorPdf`. The root namespace is `BlazorPdf`.

The viewer has a scrollable page area, a toolbar (thumbnails, previous and next page, page number, zoom, rotate, find, print, download, fullscreen), a text layer for selecting and searching text, links, form fields and a light and dark theme. It targets .NET 10 and .NET 11.

Documentation and a live demo: <https://pinatalabs.github.io/BlazorPdf/>.

## Install

```
dotnet add package PinataLabs.BlazorPdf
```

The viewer talks to JavaScript, so it needs an interactive render mode (Blazor Server, WebAssembly or Auto). On a statically rendered page it shows the toolbar but loads nothing.

Add the component styles to your app. The default Blazor templates already link `YourApp.styles.css` in `App.razor` (or `index.html`). That file includes the scoped styles of every Razor class library, so no extra step is needed. If you removed that link, add it back:

```html
<link rel="stylesheet" href="@Assets["YourApp.styles.css"]" />
```

The JavaScript module loads `pdf_viewer.css` from the package by itself on first use.

## Use

```razor
@using BlazorPdf

<PdfViewer Url="files/sample.pdf"
           @bind-Page="page"
           Zoom="PdfZoom.PageWidth"
           Height="80vh"
           Toolbar="PdfToolbarItems.All & ~PdfToolbarItems.Print"
           DownloadFileName="report.pdf"
           OnLoaded="info => pageCount = info.PageCount"
           OnPageChanged="HandlePageChanged"
           @ref="viewer" />

@code {
    private PdfViewer viewer = default!;
    private int page = 1;
    private int pageCount;

    private Task Jump() => viewer.GoToPageAsync(5);

    private void HandlePageChanged(PdfPageChangedEventArgs e) =>
                            Console.WriteLine($"{e.PreviousPage} to {e.Page}");
}
```

Set either `Url` or `Data`. Setting both throws `InvalidOperationException`. A relative `Url` resolves against the page address. The server that hosts the file must allow the request (same origin, or CORS for other origins).

To show a document you hold in memory, use `Data="bytes"` or call `await viewer.LoadAsync(bytes)` (also accepts a `Stream`).

## Parameters

| Parameter | Type | Default | Notes |
| --- | --- | --- | --- |
| `Url` | `string?` | none | Address of the PDF. |
| `Data` | `byte[]?` | none | Bytes of the PDF. |
| `Password` | `string?` | none | For encrypted PDFs. Without it the viewer raises `PasswordRequired`. |
| `Page` | `int` | `1` | Current page, from 1. Supports `@bind-Page`. Must be at least 1. |
| `Zoom` | `PdfZoom` | `PdfZoom.Auto` | Supports `@bind-Zoom`. |
| `Rotation` | `PdfRotation` | `None` | Supports `@bind-Rotation`. Turns the whole document, not single pages. |
| `Width` | `string` | `100%` | A CSS length. |
| `Height` | `string` | `600px` | A CSS length. The page area scrolls inside it. |
| `Toolbar` | `PdfToolbarItems` | `All` | Flags that choose the controls. `None` hides the toolbar. |
| `ShowThumbnails` | `bool` | `false` | Supports `@bind-ShowThumbnails`. |
| `ScrollMode` | `PdfScrollMode` | `Vertical` | `Vertical`, `Horizontal`, `Wrapped` or `Page`. |
| `SpreadMode` | `PdfSpreadMode` | `None` | `None`, `Odd` or `Even`. |
| `DownloadFileName` | `string?` | last segment of the URL | File name used by the download button. |
| `Theme` | `PdfTheme` | `Auto` | `Auto` follows `prefers-color-scheme`. |
| `Labels` | `PdfViewerLabels` | English | Every tooltip and message, for localisation. |

Wrong values throw when the parameters are set: a page below 1, an undefined enum value, or a `Width` or `Height` that is blank or contains `;`, `{`, `}`, quotes or angle brackets.

## Events

| Event | Argument | Raised when |
| --- | --- | --- |
| `OnLoaded` | `PdfDocumentInfo` | A document loaded. Has `PageCount`, `Title`, `Author`, `Subject`, `Keywords`, `Creator`, `Producer`, `CreationDate`, `ModificationDate`, `PdfVersion` and `FileSizeBytes`. It comes before the first page and zoom events. |
| `OnPageChanged` | `PdfPageChangedEventArgs` | The current page changed. Has `Page`, `PreviousPage` and `PageCount`. |
| `OnZoomChanged` | `PdfZoomChangedEventArgs` | The scale changed, also when a fit mode follows a resize. Has `Scale` and `ZoomValue`. |
| `OnFindResult` | `PdfFindResult` | A find started or its count changed. Has `Query`, `Current`, `Total` and `State`. |
| `OnError` | `PdfError` | Loading failed. Has `Kind` and `Message`. The viewer also shows the error in its page area. |
| `PageChanged`, `ZoomChanged`, `RotationChanged`, `ShowThumbnailsChanged` | the value | For `@bind-`. |

## Methods

Call these on the component reference. All of them return `Task`.

| Method | Does |
| --- | --- |
| `GoToPageAsync(int)`, `NextPageAsync()`, `PreviousPageAsync()`, `FirstPageAsync()`, `LastPageAsync()` | Page navigation. A page above the page count goes to the last page. |
| `ZoomInAsync()`, `ZoomOutAsync()` | Step through 25, 50, 75, 100, 125, 150, 200, 300 and 400 percent. Zoom is limited to 10 to 1000 percent. |
| `SetZoomAsync(PdfZoom)` | `PdfZoom.Auto`, `PageWidth`, `PageFit`, `ActualSize`, `Percent(150)` or `FromScale(1.5)`. |
| `RotateClockwiseAsync()`, `RotateCounterClockwiseAsync()` | Turn all pages by 90 degrees. |
| `FindAsync(string, PdfFindOptions?)`, `FindNextAsync()`, `FindPreviousAsync()`, `ClearFindAsync()` | Search the text layer. `PdfFindOptions` has `CaseSensitive`, `WholeWord`, `HighlightAll` (default true) and `MatchDiacritics`. |
| `PrintAsync()` | Renders each page at 150 dpi into a hidden frame and opens the print dialog. |
| `DownloadAsync()` | Saves the original file through the browser. |
| `ToggleThumbnailsAsync()`, `ToggleFullscreenAsync()` | Sidebar and fullscreen. |
| `LoadAsync(byte[])`, `LoadAsync(Stream)`, `ReloadAsync()` | Show a document from memory, or load the current source again. |

A load that starts while another one runs replaces it. Only the newest document is shown.

## Toolbar flags

`PdfToolbarItems` is a flags enum and the only thing that decides what the toolbar shows.

| Flag | Control |
| --- | --- |
| `Thumbnails` | Thumbnail sidebar toggle |
| `Navigation` | Previous and next page |
| `FirstLast` | First and last page |
| `PageNumber` | Page input with "/ total" |
| `Zoom` | Zoom out, zoom in and the percent |
| `ZoomSelect` | Zoom drop-down with the fit modes and presets |
| `Rotate` | Rotate both ways |
| `Find` | Find button and find bar |
| `Print`, `Download`, `Fullscreen` | One button each |
| `All`, `None` | Every control, or no toolbar |

```razor
<PdfViewer Url="a.pdf" Toolbar="PdfToolbarItems.Navigation | PdfToolbarItems.PageNumber | PdfToolbarItems.Download" />
```

## Keyboard

When focus is inside the viewer: Ctrl or Cmd plus F opens find (only if `Find` is in the toolbar), Ctrl or Cmd plus `+`, `-` and `0` zoom in, zoom out and reset to actual size (only if `Zoom` is in the toolbar). In the find box Enter and Shift+Enter go to the next and previous match, and Escape closes the bar. Page Up, Page Down, Home, End and the arrow keys scroll the page area.

## Theming

`Theme="PdfTheme.Dark"` or `Light` forces a scheme. `Auto` follows the browser. The pages of the PDF stay white in both.

Every colour is a CSS custom property on the `.pdfv` element. Override them from your own CSS, for example with `::deep` or a global rule:

```css
.pdfv {
    --pdfv-accent: #0a7a4b;
    --pdfv-toolbar-bg: #fffdf7;
    --pdfv-radius: 4px;
}
```

The properties are `--pdfv-bg`, `--pdfv-toolbar-bg`, `--pdfv-toolbar-fg`, `--pdfv-muted`, `--pdfv-border`, `--pdfv-hover`, `--pdfv-pressed`, `--pdfv-accent`, `--pdfv-accent-fg`, `--pdfv-stage-bg`, `--pdfv-input-bg`, `--pdfv-overlay-bg`, `--pdfv-error`, `--pdfv-radius`, `--pdfv-control-size`, `--pdfv-sidebar-width` and `--pdfv-font`.

## Limits

- One rotation applies to all pages. pdf.js has no per-page rotation in its viewer.
- Print renders pages as images. Text in the printout is not selectable, and the page size of the first page sets the sheet size.
- The viewer has no outline, attachment or annotation editing views.

## Build from source

You need the .NET 11 SDK (it builds both target frameworks), Node.js 22 or later and pnpm 10.

```
dotnet build
```

The build runs `pnpm install --frozen-lockfile` and `pnpm run build` in `src/BlazorPdf/Client` when the TypeScript changed. The script bundles `src/index.ts` with esbuild into `src/BlazorPdf/wwwroot/blazorpdf.js` and copies the pdf.js worker, CSS, CMaps, standard fonts and decoders next to it. The output is not committed. Pass `-p:SkipClientBuild=true` to skip the step. Do not build one framework alone with `-f` on a clean checkout, because the client build runs in the outer build. Run it once without `-f` first.

```
dotnet test tests/BlazorPdf.Tests             # bUnit tests, both frameworks
cd tests/e2e && pnpm install && npx playwright install chromium && pnpm test
dotnet pack src/BlazorPdf -c Release          # writes the .nupkg to src/BlazorPdf/bin/Release
dotnet run --project samples/BlazorPdf.Demo   # http://localhost:5199, every parameter and event
cd docs-website && pnpm install && pnpm run build:demo && pnpm start   # the docs site, with the WebAssembly demo
```

To write a CycloneDX software bill of materials for a packed package, run `dotnet tool restore` and then `bash eng/generate-sbom.sh <packages-dir>`. It lists the NuGet dependencies of both target frameworks and the npm packages bundled into `wwwroot`, such as pdf.js. Each stable GitHub Release attaches it as `PinataLabs.BlazorPdf.<version>.cdx.json`.

The end-to-end tests start the demo, drive it in Chromium and write screenshots to `tests/e2e/screenshots`. `samples/BlazorPdf.Demo/tools/make-sample-pdfs.mjs` generates the demo PDFs.

## License

The code in this repository is under the Apache License 2.0 (see `LICENSE`). The package bundles pdf.js, also Apache License 2.0, copyright Mozilla Foundation. Its license text ships as `wwwroot/LICENSE.pdfjs`, and `THIRD-PARTY-NOTICES.md` lists the font, CMap and decoder components.
