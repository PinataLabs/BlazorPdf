---
id: getting-started
title: Getting started
---

## Install

```bash
dotnet add package PinataLabs.BlazorPdf
```

## Add the namespace

Add the namespace to `_Imports.razor`, or put `@using BlazorPdf` on the page.

```razor
@using BlazorPdf
```

## Styles

The component styles come with your app's scoped style bundle. The default Blazor templates already link `YourApp.styles.css` in `App.razor` (or `index.html`). That file includes the scoped styles of every Razor class library, so no extra step is needed.

If you removed that link, add it back:

```html
<link rel="stylesheet" href="@Assets["YourApp.styles.css"]" />
```

The JavaScript module loads `pdf_viewer.css` from the package by itself on first use. The package files are served from `_content/PinataLabs.BlazorPdf/`.

## Render mode

The viewer talks to JavaScript, so it needs an interactive render mode. Blazor Server, WebAssembly and Auto all work.

On a statically rendered page the viewer shows its toolbar but loads nothing. Set a render mode on the page or the component:

```razor
@page "/report"
@rendermode InteractiveServer
```

In a standalone WebAssembly app every component is interactive, so no render mode is needed.

## First document

```razor
@page "/report"
@rendermode InteractiveServer
@using BlazorPdf

<PdfViewer Url="files/report.pdf" Height="80vh" />
```

Put the PDF in `wwwroot/files/report.pdf`. A relative `Url` resolves against the page address. The server that hosts the file must allow the request. Use the same origin, or enable CORS for other origins.

To show a document you hold in memory, use `Data` or call `LoadAsync`:

```razor
<PdfViewer Data="bytes" />
```

Set either `Url` or `Data`. Setting both throws `InvalidOperationException`.

## A fuller example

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

## Blazor Server

Nothing else is needed. With `Url`, the browser fetches the PDF itself. With `Data` or `LoadAsync`, the server sends the bytes to the browser over the circuit, so prefer `Url` for large documents.

## Blazor WebAssembly

Nothing else is needed. The library works with trimming and with the default publish settings. The [live demo](live-demo) is a standalone WebAssembly app published this way, and its source is in `samples/BlazorPdf.WasmDemo`.

When the app is hosted under a sub path, such as GitHub Pages, set `<base href>` to that path. The viewer finds its files from the module location, so the package assets still load.

## Build from source

You need the .NET 11 SDK (it builds both target frameworks), Node.js 22 or later and pnpm 10.

```bash
dotnet build
```

The build runs `pnpm install --frozen-lockfile` and `pnpm run build` in `src/BlazorPdf/Client` when the TypeScript changed. A project in the same repository that references `src/BlazorPdf` must import `eng/EnsureClient.targets`, as the demo projects do.
