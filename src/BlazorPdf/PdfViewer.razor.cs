using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace BlazorPdf;

/// <summary>
/// A PDF viewer built on Mozilla pdf.js. Set <see cref="Url"/> or <see cref="Data"/> to show a document.
/// The viewer needs an interactive render mode because it talks to JavaScript.
/// </summary>
public partial class PdfViewer : ComponentBase, IAsyncDisposable
{
    private const string ModulePath = "./_content/BlazorPdf.PdfJs/blazorpdf.js";

    private readonly CancellationTokenSource _lifetime = new();
    private ElementReference _root;
    private ElementReference _findInput;
    private IJSObjectReference? _module;
    private IJSObjectReference? _controller;
    private DotNetObjectReference<PdfViewerCallbacks>? _callbacks;
    private PdfViewState _state = new();
    private PdfSource? _source;
    private ParameterSnapshot _applied;
    private bool _disposed;
    private bool _focusFind;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    /// <summary>The address of the PDF. Relative addresses resolve against the page. Use either this or <see cref="Data"/>.</summary>
    [Parameter]
    public string? Url { get; set; }

    /// <summary>The bytes of the PDF. Use either this or <see cref="Url"/>.</summary>
    [Parameter]
    public byte[]? Data { get; set; }

    /// <summary>The password of an encrypted PDF.</summary>
    [Parameter]
    public string? Password { get; set; }

    /// <summary>The current page, starting at 1. Supports <c>@bind-Page</c>.</summary>
    [Parameter]
    public int Page { get; set; } = 1;

    /// <summary>Raised when the user or the document moves to another page.</summary>
    [Parameter]
    public EventCallback<int> PageChanged { get; set; }

    /// <summary>The zoom level. Supports <c>@bind-Zoom</c>.</summary>
    [Parameter]
    public PdfZoom Zoom { get; set; }

    /// <summary>Raised when the zoom level changes, for example from the toolbar.</summary>
    [Parameter]
    public EventCallback<PdfZoom> ZoomChanged { get; set; }

    /// <summary>The rotation of all pages. Supports <c>@bind-Rotation</c>.</summary>
    [Parameter]
    public PdfRotation Rotation { get; set; }

    /// <summary>Raised when the rotation changes.</summary>
    [Parameter]
    public EventCallback<PdfRotation> RotationChanged { get; set; }

    /// <summary>A CSS length for the width of the viewer.</summary>
    [Parameter]
    public string Width { get; set; } = "100%";

    /// <summary>A CSS length for the height of the viewer.</summary>
    [Parameter]
    public string Height { get; set; } = "600px";

    /// <summary>The toolbar controls to show. <see cref="PdfToolbarItems.None"/> hides the toolbar.</summary>
    [Parameter]
    public PdfToolbarItems Toolbar { get; set; } = PdfToolbarItems.All;

    /// <summary>Whether the thumbnail sidebar is open. Supports <c>@bind-ShowThumbnails</c>.</summary>
    [Parameter]
    public bool ShowThumbnails { get; set; }

    /// <summary>Raised when the thumbnail sidebar opens or closes.</summary>
    [Parameter]
    public EventCallback<bool> ShowThumbnailsChanged { get; set; }

    /// <summary>How pages are laid out when scrolling.</summary>
    [Parameter]
    public PdfScrollMode ScrollMode { get; set; }

    /// <summary>How pages join into spreads.</summary>
    [Parameter]
    public PdfSpreadMode SpreadMode { get; set; }

    /// <summary>The file name of a download. By default it is the last segment of the URL, or <c>document.pdf</c>.</summary>
    [Parameter]
    public string? DownloadFileName { get; set; }

    /// <summary>The colour scheme of the viewer chrome.</summary>
    [Parameter]
    public PdfTheme Theme { get; set; }

    /// <summary>The text of every label. Replace it to localise the viewer.</summary>
    [Parameter]
    public PdfViewerLabels Labels { get; set; } = new();

    /// <summary>Raised once a document has loaded and its first pages are laid out.</summary>
    [Parameter]
    public EventCallback<PdfDocumentInfo> OnLoaded { get; set; }

    /// <summary>Raised when the current page changes.</summary>
    [Parameter]
    public EventCallback<PdfPageChangedEventArgs> OnPageChanged { get; set; }

    /// <summary>Raised when the scale changes, including changes from resizing a fit-to-width view.</summary>
    [Parameter]
    public EventCallback<PdfZoomChangedEventArgs> OnZoomChanged { get; set; }

    /// <summary>Raised when a find produces or updates a result.</summary>
    [Parameter]
    public EventCallback<PdfFindResult> OnFindResult { get; set; }

    /// <summary>Raised when a document fails to load. The viewer also shows the error.</summary>
    [Parameter]
    public EventCallback<PdfError> OnError { get; set; }

    private string ShortcutList => string.Join(' ', new[] { Has(PdfToolbarItems.Find) ? "find" : null, Has(PdfToolbarItems.Zoom) ? "zoom" : null }.OfType<string>());

    private string StateName => _state.Load switch
    {
        PdfLoadState.Loading => "loading",
        PdfLoadState.Loaded => "loaded",
        PdfLoadState.Failed => "failed",
        _ => "empty",
    };

    private int ZoomPercent => (int)Math.Round(_state.Scale * 100, MidpointRounding.AwayFromZero);

    private string FindStatusText => _state.FindResult switch
    {
        null => "",
        { State: PdfFindState.Pending } => Labels.FindPending,
        { State: PdfFindState.NotFound } => Labels.FindNotFound,
        { Total: > 0 } result => string.Format(CultureInfo.CurrentCulture, Labels.FindMatchCount, result.Current, result.Total),
        _ => "",
    };

    /// <inheritdoc />
    public override async Task SetParametersAsync(ParameterView parameters)
    {
        parameters.SetParameterProperties(this);
        Validate();
        await base.SetParametersAsync(ParameterView.Empty);
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _applied = Snapshot();
        _source = SourceFromParameters();
        _state = _state with
        {
            Page = Page,
            Zoom = Zoom,
            Rotation = Rotation,
            ThumbnailsOpen = ShowThumbnails,
            Load = _source is null ? new PdfLoadState.Empty() : new PdfLoadState.Loading(),
        };
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        var previous = _applied;
        var current = Snapshot();
        _applied = current;
        if (current == previous)
        {
            return;
        }

        if (current.Page != previous.Page && current.Page != _state.Page)
        {
            _state = _state with { Page = current.Page };
            await CallAsync("setPage", current.Page);
        }

        if (current.Zoom != previous.Zoom && current.Zoom != _state.Zoom)
        {
            _state = _state with { Zoom = current.Zoom };
            await CallAsync("setZoom", current.Zoom.Value);
        }

        if (current.Rotation != previous.Rotation && current.Rotation != _state.Rotation)
        {
            _state = _state with { Rotation = current.Rotation };
            await CallAsync("setRotation", (int)current.Rotation);
        }

        if (current.ShowThumbnails != previous.ShowThumbnails && current.ShowThumbnails != _state.ThumbnailsOpen)
        {
            _state = _state with { ThumbnailsOpen = current.ShowThumbnails };
            await CallAsync("setThumbnailsVisible", current.ShowThumbnails);
        }

        if (current.ScrollMode != previous.ScrollMode)
        {
            await CallAsync("setScrollMode", (int)current.ScrollMode);
        }

        if (current.SpreadMode != previous.SpreadMode)
        {
            await CallAsync("setSpreadMode", (int)current.SpreadMode);
        }

        if (current.Url != previous.Url || !ReferenceEquals(current.Data, previous.Data) || current.Password != previous.Password)
        {
            _source = SourceFromParameters();
            await LoadSourceAsync();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await InitializeControllerAsync();
        }
        else if (_focusFind)
        {
            _focusFind = false;
            await _findInput.FocusAsync();
        }
    }

    /// <summary>Goes to a page. A page above the page count goes to the last page.</summary>
    public ValueTask GoToPageAsync(int page)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        return CallAsync("setPage", _state.PageCount > 0 ? Math.Min(page, _state.PageCount) : page);
    }

    /// <summary>Goes to the next page. It does nothing on the last page.</summary>
    public ValueTask NextPageAsync() => _state.Page < _state.PageCount ? GoToPageAsync(_state.Page + 1) : ValueTask.CompletedTask;

    /// <summary>Goes to the previous page. It does nothing on the first page.</summary>
    public ValueTask PreviousPageAsync() => _state.Page > 1 ? GoToPageAsync(_state.Page - 1) : ValueTask.CompletedTask;

    /// <summary>Goes to the first page.</summary>
    public ValueTask FirstPageAsync() => GoToPageAsync(1);

    /// <summary>Goes to the last page.</summary>
    public ValueTask LastPageAsync() => _state.PageCount > 0 ? GoToPageAsync(_state.PageCount) : ValueTask.CompletedTask;

    /// <summary>Zooms to the next larger step of 25, 50, 75, 100, 125, 150, 200, 300 and 400 percent.</summary>
    public ValueTask ZoomInAsync() => SetZoomAsync(PdfZoom.StepIn(_state.Scale));

    /// <summary>Zooms to the next smaller step.</summary>
    public ValueTask ZoomOutAsync() => SetZoomAsync(PdfZoom.StepOut(_state.Scale));

    /// <summary>Sets the zoom level.</summary>
    public ValueTask SetZoomAsync(PdfZoom zoom)
    {
        _state = _state with { Zoom = zoom };
        return CallAsync("setZoom", zoom.Value);
    }

    /// <summary>Rotates every page 90 degrees clockwise.</summary>
    public ValueTask RotateClockwiseAsync() => SetRotationAsync(Rotate(_state.Rotation, 90));

    /// <summary>Rotates every page 90 degrees counter-clockwise.</summary>
    public ValueTask RotateCounterClockwiseAsync() => SetRotationAsync(Rotate(_state.Rotation, 270));

    /// <summary>Finds text and opens the find bar. An empty query clears the find.</summary>
    public async ValueTask FindAsync(string query, PdfFindOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        _state = _state with { FindOpen = true, FindQuery = query, FindOptions = options ?? _state.FindOptions };
        _focusFind = true;
        StateHasChanged();
        await SendFindAsync(again: false, previous: false);
    }

    /// <summary>Goes to the next match.</summary>
    public ValueTask FindNextAsync() => SendFindAsync(again: true, previous: false);

    /// <summary>Goes to the previous match.</summary>
    public ValueTask FindPreviousAsync() => SendFindAsync(again: true, previous: true);

    /// <summary>Removes the highlights and the result of the find.</summary>
    public async ValueTask ClearFindAsync()
    {
        _state = _state with { FindResult = null };
        await CallAsync("clearFind");
    }

    /// <summary>Opens the print dialog for the whole document.</summary>
    public ValueTask PrintAsync() => CallAsync("print");

    /// <summary>Saves the document through the browser.</summary>
    public ValueTask DownloadAsync() => CallAsync("download", DownloadFileName);

    /// <summary>Shows or hides the thumbnail sidebar.</summary>
    public async ValueTask ToggleThumbnailsAsync()
    {
        var open = !_state.ThumbnailsOpen;
        _state = _state with { ThumbnailsOpen = open };
        await CallAsync("setThumbnailsVisible", open);
        await ShowThumbnailsChanged.InvokeAsync(open);
    }

    /// <summary>Enters or leaves browser fullscreen for the viewer.</summary>
    public ValueTask ToggleFullscreenAsync() => CallAsync("toggleFullscreen");

    /// <summary>Shows a document from memory. The next change of <see cref="Url"/> or <see cref="Data"/> replaces it.</summary>
    public Task LoadAsync(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0)
        {
            throw new ArgumentException("The document has no bytes.", nameof(data));
        }

        _source = new PdfSource.FromBytes(data);
        return LoadSourceAsync();
    }

    /// <summary>Reads a stream to its end and shows it as a document.</summary>
    public async Task LoadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        await LoadAsync(buffer.ToArray());
    }

    /// <summary>Loads the current source again.</summary>
    public Task ReloadAsync() => LoadSourceAsync();

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _lifetime.CancelAsync();
        try
        {
            if (_controller is not null)
            {
                await _controller.InvokeVoidAsync("dispose");
                await _controller.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or OperationCanceledException or ObjectDisposedException)
        {
            // The circuit or page is already gone, so there is nothing left to release on the JS side.
        }

        _callbacks?.Dispose();
        _lifetime.Dispose();
    }

    internal async Task HandleDocumentLoadedAsync(PdfDocumentInfo info)
    {
        await InvokeAsync(() =>
        {
            _state = _state with { Load = new PdfLoadState.Loaded(info) };
            StateHasChanged();
        });
        await OnLoaded.InvokeAsync(info);
    }

    internal async Task HandlePageChangedAsync(int page, int previous, int count)
    {
        await InvokeAsync(() =>
        {
            _state = _state with { Page = page };
            StateHasChanged();
        });
        await PageChanged.InvokeAsync(page);
        await OnPageChanged.InvokeAsync(new PdfPageChangedEventArgs(page, previous, count));
    }

    internal async Task HandleScaleChangedAsync(double scale, string? presetValue)
    {
        var clamped = Math.Clamp(scale, PdfZoom.MinScale, PdfZoom.MaxScale);
        var zoom = PdfZoom.TryParse(presetValue, out var named) ? named : PdfZoom.FromScale(clamped);
        var zoomChanged = false;
        await InvokeAsync(() =>
        {
            zoomChanged = zoom != _state.Zoom;
            _state = _state with { Scale = clamped, Zoom = zoom };
            StateHasChanged();
        });
        if (zoomChanged)
        {
            await ZoomChanged.InvokeAsync(zoom);
        }

        await OnZoomChanged.InvokeAsync(new PdfZoomChangedEventArgs(clamped, zoom));
    }

    internal async Task HandleRotationChangedAsync(int degrees)
    {
        var rotation = (PdfRotation)degrees;
        await InvokeAsync(() =>
        {
            _state = _state with { Rotation = rotation };
            StateHasChanged();
        });
        await RotationChanged.InvokeAsync(rotation);
    }

    internal async Task HandleFindResultAsync(string? query, PdfFindState state, int current, int total)
    {
        PdfFindResult? result = null;
        await InvokeAsync(() =>
        {
            result = new PdfFindResult(query ?? _state.FindQuery, current, total, state);
            _state = _state with { FindResult = result };
            StateHasChanged();
        });
        await OnFindResult.InvokeAsync(result!);
    }

    internal async Task HandleErrorAsync(PdfError error)
    {
        await InvokeAsync(() =>
        {
            _state = _state with { Load = new PdfLoadState.Failed(error) };
            StateHasChanged();
        });
        await OnError.InvokeAsync(error);
    }

    internal Task HandleProgressAsync(double loaded, double total) => InvokeAsync(() =>
    {
        if (_state.Load is PdfLoadState.Loading && total > 0)
        {
            _state = _state with { Load = new PdfLoadState.Loading(Math.Clamp(loaded / total, 0, 1)) };
            StateHasChanged();
        }
    });

    internal async Task HandleShortcutAsync(string name)
    {
        switch (name)
        {
            case "find":
                await InvokeAsync(OpenFind);
                break;
            case "zoomIn":
                await ZoomInAsync();
                break;
            case "zoomOut":
                await ZoomOutAsync();
                break;
            case "zoomReset":
                await SetZoomAsync(PdfZoom.ActualSize);
                break;
        }
    }

    private static PdfRotation Rotate(PdfRotation current, int degrees) => (PdfRotation)(((int)current + degrees) % 360);

    private static bool IsSafeCssLength(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.IndexOfAny([';', '{', '}', '"', '\'', '<', '>']) < 0;

    private bool Has(PdfToolbarItems item) => (Toolbar & item) == item;

    private bool HasAny(PdfToolbarItems items) => (Toolbar & items) != 0;

    private ParameterSnapshot Snapshot() => new(Url, Data, Password, Page, Zoom, Rotation, ShowThumbnails, ScrollMode, SpreadMode);

    private PdfSource? SourceFromParameters() => Data is not null
        ? new PdfSource.FromBytes(Data)
        : string.IsNullOrWhiteSpace(Url) ? null : new PdfSource.FromUrl(Url);

    private void Validate()
    {
        if (Url is not null && Data is not null)
        {
            throw new InvalidOperationException($"{nameof(PdfViewer)} takes either {nameof(Url)} or {nameof(Data)}, not both.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(Page, 1, nameof(Page));
        ArgumentNullException.ThrowIfNull(Labels, nameof(Labels));
        if (!Enum.IsDefined(Rotation))
        {
            throw new ArgumentOutOfRangeException(nameof(Rotation), Rotation, "Rotation must be 0, 90, 180 or 270 degrees.");
        }

        if (!Enum.IsDefined(ScrollMode))
        {
            throw new ArgumentOutOfRangeException(nameof(ScrollMode), ScrollMode, null);
        }

        if (!Enum.IsDefined(SpreadMode))
        {
            throw new ArgumentOutOfRangeException(nameof(SpreadMode), SpreadMode, null);
        }

        if (!Enum.IsDefined(Theme))
        {
            throw new ArgumentOutOfRangeException(nameof(Theme), Theme, null);
        }

        if ((Toolbar & ~PdfToolbarItems.All) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Toolbar), Toolbar, "Toolbar has bits that are not in PdfToolbarItems.");
        }

        if (!IsSafeCssLength(Width))
        {
            throw new ArgumentException("Width must be a CSS length such as 100% or 40rem.", nameof(Width));
        }

        if (!IsSafeCssLength(Height))
        {
            throw new ArgumentException("Height must be a CSS length such as 600px or 80vh.", nameof(Height));
        }
    }

    private async Task InitializeControllerAsync()
    {
        IJSObjectReference? module = null;
        IJSObjectReference? controller = null;
        DotNetObjectReference<PdfViewerCallbacks>? callbacks = null;
        try
        {
            module = await JS.InvokeAsync<IJSObjectReference>("import", _lifetime.Token, ModulePath);
            callbacks = DotNetObjectReference.Create(new PdfViewerCallbacks(this));
            var options = new
            {
                page = _state.Page,
                zoom = _state.Zoom.Value,
                rotation = (int)_state.Rotation,
                scrollMode = (int)ScrollMode,
                spreadMode = (int)SpreadMode,
            };
            controller = await module.InvokeAsync<IJSObjectReference>("create", _lifetime.Token, _root, callbacks, options);
        }
        catch (Exception ex) when (_disposed && ex is JSDisconnectedException or JSException or OperationCanceledException)
        {
            controller = null;
        }

        if (_disposed || controller is null)
        {
            await ReleaseAsync(controller, module, callbacks);
            return;
        }

        _module = module;
        _controller = controller;
        _callbacks = callbacks;
        if (_state.ThumbnailsOpen)
        {
            await CallAsync("setThumbnailsVisible", true);
        }

        await LoadSourceAsync();
    }

    private static async Task ReleaseAsync(IJSObjectReference? controller, IJSObjectReference? module, IDisposable? callbacks)
    {
        try
        {
            if (controller is not null)
            {
                await controller.InvokeVoidAsync("dispose");
                await controller.DisposeAsync();
            }

            if (module is not null)
            {
                await module.DisposeAsync();
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or OperationCanceledException or ObjectDisposedException)
        {
            // The page is already gone, so there is nothing left to release.
        }

        callbacks?.Dispose();
    }

    private async Task LoadSourceAsync()
    {
        if (_source is null)
        {
            _state = _state with { Load = new PdfLoadState.Empty(), FindResult = null };
            StateHasChanged();
            return;
        }

        _state = _state with { Load = new PdfLoadState.Loading(), FindResult = null };
        StateHasChanged();
        if (_controller is null)
        {
            return;
        }

        object source = _source switch
        {
            PdfSource.FromUrl from => new { url = from.Url },
            PdfSource.FromBytes from => new { data = from.Data },
            _ => throw new InvalidOperationException("Unknown source."),
        };
        await CallAsync("load", source, Password);
    }

    private async ValueTask SetRotationAsync(PdfRotation rotation)
    {
        _state = _state with { Rotation = rotation };
        await CallAsync("setRotation", (int)rotation);
    }

    private async ValueTask SendFindAsync(bool again, bool previous)
    {
        if (_state.FindQuery.Length == 0)
        {
            await ClearFindAsync();
            return;
        }

        var options = _state.FindOptions;
        var wire = new
        {
            caseSensitive = options.CaseSensitive,
            wholeWord = options.WholeWord,
            highlightAll = options.HighlightAll,
            matchDiacritics = options.MatchDiacritics,
        };
        await CallAsync("find", _state.FindQuery, wire, again, previous);
    }

    private async ValueTask CallAsync(string method, params object?[] args)
    {
        if (_controller is null)
        {
            if (_disposed)
            {
                return;
            }

            return;
        }

        try
        {
            await _controller.InvokeVoidAsync(method, args);
        }
        catch (Exception ex) when (_disposed && ex is JSDisconnectedException or JSException or OperationCanceledException or ObjectDisposedException)
        {
            // The viewer was disposed while this call was in flight.
        }
    }

    private void OpenFind()
    {
        if (!Has(PdfToolbarItems.Find))
        {
            return;
        }

        _state = _state with { FindOpen = true };
        _focusFind = true;
        StateHasChanged();
    }

    private async Task ToggleFind()
    {
        if (_state.FindOpen)
        {
            await CloseFind();
        }
        else
        {
            OpenFind();
        }
    }

    private async Task CloseFind()
    {
        _state = _state with { FindOpen = false };
        await ClearFindAsync();
    }

    private async Task OnPageInputChanged(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var page))
        {
            await GoToPageAsync(Math.Max(page, 1));
        }
    }

    private async Task OnZoomSelectChanged(ChangeEventArgs e)
    {
        if (PdfZoom.TryParse(e.Value as string, out var zoom))
        {
            await SetZoomAsync(zoom);
        }
    }

    private async Task OnFindInput(ChangeEventArgs e)
    {
        _state = _state with { FindQuery = e.Value as string ?? "" };
        await SendFindAsync(again: false, previous: false);
    }

    private async Task OnFindKeyDown(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "Enter":
                await SendFindAsync(again: true, previous: e.ShiftKey);
                break;
            case "Escape":
                await CloseFind();
                break;
        }
    }

    private async Task SetFindOption(Func<PdfFindOptions, PdfFindOptions> change)
    {
        _state = _state with { FindOptions = change(_state.FindOptions) };
        await SendFindAsync(again: false, previous: false);
    }

    private IEnumerable<(string Value, string Text)> ZoomOptions()
    {
        yield return (PdfZoom.Auto.Value, Labels.ZoomAuto);
        yield return (PdfZoom.PageWidth.Value, Labels.ZoomPageWidth);
        yield return (PdfZoom.PageFit.Value, Labels.ZoomPageFit);
        yield return (PdfZoom.ActualSize.Value, Labels.ZoomActualSize);
        var current = _state.Zoom;
        var isPreset = current.Scale is { } scale && PdfZoom.Presets.Contains((int)Math.Round(scale * 100));
        if (!current.IsNamed && !isPreset)
        {
            yield return (current.Value, $"{(int)Math.Round(current.Scale!.Value * 100)}%");
        }

        foreach (var percent in PdfZoom.Presets)
        {
            yield return (PdfZoom.Percent(percent).Value, $"{percent}%");
        }
    }

    private string ErrorText(PdfError error) => error.Kind switch
    {
        PdfErrorKind.PasswordRequired => Labels.PasswordRequired,
        PdfErrorKind.InvalidPassword => Labels.InvalidPassword,
        _ => string.Format(CultureInfo.CurrentCulture, Labels.LoadFailed, error.Message),
    };

    private readonly record struct ParameterSnapshot(
        string? Url,
        byte[]? Data,
        string? Password,
        int Page,
        PdfZoom Zoom,
        PdfRotation Rotation,
        bool ShowThumbnails,
        PdfScrollMode ScrollMode,
        PdfSpreadMode SpreadMode);
}
