---
id: configuration
title: Configuration
---

You configure the viewer with parameters on `<PdfViewer>`.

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
| `Labels` | `PdfViewerLabels` | English | Every tooltip and message. See [localisation](theming-and-localisation#localisation). |

Wrong values throw when the parameters are set. These are a page below 1, an undefined enum value, and a `Width` or `Height` that is blank or contains `;`, `{`, `}`, quotes or angle brackets.

## Source

Set `Url` or `Data`, not both.

```razor
<PdfViewer Url="files/report.pdf" />
<PdfViewer Data="bytes" />
<PdfViewer Url="files/secret.pdf" Password="@password" />
```

The password is for encrypted files. A missing password raises `OnError` with `PasswordRequired`. A wrong one raises `InvalidPassword`.

## Page, zoom and rotation

These three support two-way binding.

```razor
<PdfViewer Url="files/report.pdf"
           @bind-Page="page"
           @bind-Zoom="zoom"
           @bind-Rotation="rotation" />

@code {
    private int page = 1;
    private PdfZoom zoom = PdfZoom.PageWidth;
    private PdfRotation rotation = PdfRotation.None;
}
```

`PdfZoom` has these values:

| Value | Meaning |
| --- | --- |
| `PdfZoom.Auto` | The default fit. |
| `PdfZoom.PageWidth` | Fit the page width to the viewer. |
| `PdfZoom.PageFit` | Fit the whole page. |
| `PdfZoom.ActualSize` | 100 percent. |
| `PdfZoom.Percent(150)` | A fixed percent. |
| `PdfZoom.FromScale(1.5)` | A fixed scale. |

Zoom is limited to 10 to 1000 percent.

`PdfRotation` is `None`, `Rotate90`, `Rotate180` or `Rotate270`. One rotation applies to all pages.

## Layout

```razor
<PdfViewer Url="files/book.pdf"
           ScrollMode="PdfScrollMode.Wrapped"
           SpreadMode="PdfSpreadMode.Odd"
           Width="900px"
           Height="70vh" />
```

`ScrollMode.Page` shows one page at a time. `SpreadMode.Odd` and `Even` put two pages in a row, starting the first spread on an odd or even page.

## Toolbar flags

`PdfToolbarItems` is a flags enum. It alone decides what the toolbar shows.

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

Combine flags to pick controls:

```razor
<PdfViewer Url="files/a.pdf"
           Toolbar="PdfToolbarItems.Navigation | PdfToolbarItems.PageNumber | PdfToolbarItems.Download" />
```

Remove a control from the full set:

```razor
<PdfViewer Url="files/a.pdf" Toolbar="PdfToolbarItems.All & ~PdfToolbarItems.Print" />
```

Hide the toolbar:

```razor
<PdfViewer Url="files/a.pdf" Toolbar="PdfToolbarItems.None" />
```

Keyboard shortcuts follow the flags. Ctrl or Cmd plus F opens find only if `Find` is set. Ctrl or Cmd plus `+`, `-` and `0` zoom only if `Zoom` is set.

## Downloads

The download button saves the original file. `DownloadFileName` sets its name. Without it, the viewer uses the last segment of the URL.

```razor
<PdfViewer Url="files/q3.pdf" DownloadFileName="quarterly-report.pdf" />
```

## Limits

- One rotation applies to all pages.
- Print renders pages as images. Text in the printout is not selectable, and the page size of the first page sets the sheet size.
- The viewer has no outline, attachment or annotation editing views.
