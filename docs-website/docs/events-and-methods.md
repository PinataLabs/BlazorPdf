---
id: events-and-methods
title: Events and methods
---

## Events

Each event is an `EventCallback` parameter on `<PdfViewer>`.

| Event | Argument | Raised when |
| --- | --- | --- |
| `OnLoaded` | `PdfDocumentInfo` | A document loaded. It comes before the first page and zoom events. |
| `OnPageChanged` | `PdfPageChangedEventArgs` | The current page changed. |
| `OnZoomChanged` | `PdfZoomChangedEventArgs` | The scale changed, also when a fit mode follows a resize. |
| `OnFindResult` | `PdfFindResult` | A find started or its count changed. |
| `OnError` | `PdfError` | Loading failed. The viewer also shows the error in its page area. |
| `PageChanged`, `ZoomChanged`, `RotationChanged`, `ShowThumbnailsChanged` | the value | For `@bind-`. |

### Event arguments

| Type | Members |
| --- | --- |
| `PdfDocumentInfo` | `PageCount`, `Title`, `Author`, `Subject`, `Keywords`, `Creator`, `Producer`, `CreationDate`, `ModificationDate`, `PdfVersion`, `FileSizeBytes`. Dates are ISO 8601 strings. |
| `PdfPageChangedEventArgs` | `Page`, `PreviousPage`, `PageCount` |
| `PdfZoomChangedEventArgs` | `Scale`, `ZoomValue` |
| `PdfFindResult` | `Query`, `Current`, `Total`, `State` |
| `PdfError` | `Kind`, `Message` |

`PdfFindState` is `Found`, `NotFound`, `Wrapped` or `Pending`. `Current` is 1-based and is 0 when there is no match.

`PdfErrorKind` is `LoadFailed`, `PasswordRequired`, `InvalidPassword` or `Unknown`.

### Example

```razor
<PdfViewer Url="files/report.pdf"
           OnLoaded="HandleLoaded"
           OnPageChanged="e => current = e.Page"
           OnError="HandleError" />

@code {
    private int current;
    private string? status;

    private void HandleLoaded(PdfDocumentInfo info) =>
        status = $"{info.Title ?? "Untitled"}, {info.PageCount} pages";

    private void HandleError(PdfError error) =>
        status = error.Kind == PdfErrorKind.PasswordRequired
            ? "Enter a password."
            : error.Message;
}
```

## Methods

Take a reference to the component with `@ref`, then call its methods. All of them return `Task`.

```razor
<PdfViewer @ref="viewer" Url="files/report.pdf" />
<button @onclick="() => viewer.NextPageAsync()">Next</button>

@code {
    private PdfViewer viewer = default!;
}
```

| Method | Does |
| --- | --- |
| `GoToPageAsync(int)`, `NextPageAsync()`, `PreviousPageAsync()`, `FirstPageAsync()`, `LastPageAsync()` | Page navigation. A page above the page count goes to the last page. |
| `ZoomInAsync()`, `ZoomOutAsync()` | Step through 25, 50, 75, 100, 125, 150, 200, 300 and 400 percent. |
| `SetZoomAsync(PdfZoom)` | Set a fit mode or a fixed zoom. |
| `RotateClockwiseAsync()`, `RotateCounterClockwiseAsync()` | Turn all pages by 90 degrees. |
| `FindAsync(string, PdfFindOptions?)`, `FindNextAsync()`, `FindPreviousAsync()`, `ClearFindAsync()` | Search the text layer. |
| `PrintAsync()` | Renders each page at 150 dpi into a hidden frame and opens the print dialog. |
| `DownloadAsync()` | Saves the original file through the browser. |
| `ToggleThumbnailsAsync()`, `ToggleFullscreenAsync()` | Sidebar and fullscreen. |
| `LoadAsync(byte[])`, `LoadAsync(Stream)`, `ReloadAsync()` | Show a document from memory, or load the current source again. |

A load that starts while another one runs replaces it. Only the newest document is shown.

### Find options

`PdfFindOptions` has these properties:

| Property | Default | Meaning |
| --- | --- | --- |
| `CaseSensitive` | `false` | Match upper and lower case exactly. |
| `WholeWord` | `false` | Match whole words only. |
| `HighlightAll` | `true` | Highlight every match, not just the current one. |
| `MatchDiacritics` | `false` | Treat accented letters as different from their base letters. |

```csharp
await viewer.FindAsync("invoice", new PdfFindOptions { WholeWord = true });
await viewer.FindNextAsync();
```

### Load from memory

```csharp
byte[] bytes = await Http.GetByteArrayAsync("files/short.pdf");
await viewer.LoadAsync(bytes);
```

## Keyboard

When focus is inside the viewer:

- Ctrl or Cmd plus F opens find. This needs the `Find` flag.
- Ctrl or Cmd plus `+`, `-` and `0` zoom in, zoom out and reset to actual size. This needs the `Zoom` flag.
- In the find box, Enter and Shift+Enter go to the next and previous match. Escape closes the bar.
- Page Up, Page Down, Home, End and the arrow keys scroll the page area.
