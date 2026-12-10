---
id: theming-and-localisation
title: Theming and localisation
---

## Theme

`Theme` chooses the colour scheme of the viewer chrome.

```razor
<PdfViewer Url="files/report.pdf" Theme="PdfTheme.Dark" />
```

| Value | Meaning |
| --- | --- |
| `PdfTheme.Auto` | Follow the browser setting `prefers-color-scheme`. This is the default. |
| `PdfTheme.Light` | Always light. |
| `PdfTheme.Dark` | Always dark. |

The pages of the PDF stay white in both.

## Colours

Every colour is a CSS custom property on the `.pdfv` element. Override them from your own CSS, for example with `::deep` or a global rule:

```css
.pdfv {
    --pdfv-accent: #0a7a4b;
    --pdfv-toolbar-bg: #fffdf7;
    --pdfv-radius: 4px;
}
```

The properties are:

| Property | Controls |
| --- | --- |
| `--pdfv-bg` | Viewer background |
| `--pdfv-toolbar-bg` | Toolbar background |
| `--pdfv-toolbar-fg` | Toolbar text and icons |
| `--pdfv-muted` | Secondary text |
| `--pdfv-border` | Borders |
| `--pdfv-hover` | Hovered control |
| `--pdfv-pressed` | Pressed control |
| `--pdfv-accent` | Accent colour |
| `--pdfv-accent-fg` | Text on the accent colour |
| `--pdfv-stage-bg` | Area behind the pages |
| `--pdfv-input-bg` | Input background |
| `--pdfv-overlay-bg` | Overlay background |
| `--pdfv-error` | Error text |
| `--pdfv-radius` | Corner radius |
| `--pdfv-control-size` | Size of toolbar buttons |
| `--pdfv-sidebar-width` | Width of the thumbnail sidebar |
| `--pdfv-font` | Font family |

## Localisation

`Labels` holds every tooltip, placeholder and message. Replace the English defaults to localise the viewer. All properties are `init`-only strings on `PdfViewerLabels`.

```razor
<PdfViewer Url="files/report.pdf" Labels="labels" />

@code {
    private readonly PdfViewerLabels labels = new()
    {
        Toolbar = "Werkzeugleiste",
        PreviousPage = "Vorherige Seite",
        NextPage = "Nächste Seite",
        Find = "Im Dokument suchen",
        FindPlaceholder = "Im Dokument suchen",
        FindMatchCount = "{0} von {1} Treffern",
        FindNotFound = "Nicht gefunden",
        Print = "Drucken",
        Download = "Herunterladen",
        Loading = "Dokument wird geladen...",
        LoadFailed = "Das Dokument konnte nicht geladen werden. {0}",
    };
}
```

Properties you leave out keep their English default. Some labels are format strings:

| Label | Placeholders |
| --- | --- |
| `FindMatchCount` | `{0}` current match, `{1}` total |
| `LoadFailed` | `{0}` the error message |

### All labels

`Toolbar`, `ToggleThumbnails`, `Thumbnails`, `FirstPage`, `PreviousPage`, `NextPage`, `LastPage`, `PageNumber`, `ZoomOut`, `ZoomIn`, `ZoomSelect`, `ZoomAuto`, `ZoomPageWidth`, `ZoomPageFit`, `ZoomActualSize`, `RotateClockwise`, `RotateCounterClockwise`, `Find`, `FindPlaceholder`, `FindPrevious`, `FindNext`, `FindClose`, `FindMatchCase`, `FindWholeWord`, `FindHighlightAll`, `FindMatchDiacritics`, `FindMatchCount`, `FindNotFound`, `FindPending`, `FindWrapped`, `Print`, `Download`, `Fullscreen`, `Loading`, `NoDocument`, `PasswordRequired`, `InvalidPassword` and `LoadFailed`.
