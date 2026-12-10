using Microsoft.JSInterop;

namespace BlazorPdf;

/// <summary>The methods the JavaScript controller calls. They forward to the viewer so the component itself is not exposed to JS.</summary>
internal sealed class PdfViewerCallbacks(PdfViewer viewer)
{
    [JSInvokable]
    public Task OnDocumentLoaded(PdfDocumentInfo info) => viewer.HandleDocumentLoadedAsync(info);

    [JSInvokable]
    public Task OnPageChanged(int page, int previous, int count) => viewer.HandlePageChangedAsync(page, previous, count);

    [JSInvokable]
    public Task OnScaleChanged(double scale, string? presetValue) => viewer.HandleScaleChangedAsync(scale, presetValue);

    [JSInvokable]
    public Task OnRotationChanged(int degrees) => viewer.HandleRotationChangedAsync(degrees);

    [JSInvokable]
    public Task OnFindResult(string? query, int state, int current, int total) => viewer.HandleFindResultAsync(query, (PdfFindState)state, current, total);

    [JSInvokable]
    public Task OnError(int kind, string message) => viewer.HandleErrorAsync(new PdfError((PdfErrorKind)kind, message));

    [JSInvokable]
    public Task OnProgress(double loaded, double total) => viewer.HandleProgressAsync(loaded, total);

    [JSInvokable]
    public Task OnShortcut(string name) => viewer.HandleShortcutAsync(name);
}
