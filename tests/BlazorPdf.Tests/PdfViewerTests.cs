using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace BlazorPdf.Tests;

public class PdfViewerTests : BunitContext
{
    private readonly FakeJs _js = new();

    public PdfViewerTests() => Services.AddSingleton<IJSRuntime>(_js);

    private FakeController Controller => _js.Module.Controller ?? throw new InvalidOperationException("The viewer has not created its controller yet.");

    private async Task<IRenderedComponent<PdfViewer>> MountAsync(Action<ComponentParameterCollectionBuilder<PdfViewer>>? parameters = null)
    {
        var cut = Render<PdfViewer>(builder =>
        {
            builder.Add(p => p.Url, "files/sample.pdf");
            parameters?.Invoke(builder);
        });
        await cut.WaitForAssertionAsync(() => Assert.Contains(_js.Module.Controller?.Calls ?? [], c => c.Method == "load"));
        return cut;
    }

    private static async Task LoadedAsync(IRenderedComponent<PdfViewer> cut, FakeModule module, int pageCount = 12)
    {
        await cut.InvokeAsync(() => module.Callbacks!.OnDocumentLoaded(new PdfDocumentInfo(pageCount, Title: "Sample")));
    }

    public static TheoryData<PdfToolbarItems, string[]> ToolbarControls => new()
    {
        { PdfToolbarItems.Thumbnails, ["button[aria-label='Show or hide thumbnails']"] },
        { PdfToolbarItems.Navigation, ["button[aria-label='Previous page']", "button[aria-label='Next page']"] },
        { PdfToolbarItems.FirstLast, ["button[aria-label='First page']", "button[aria-label='Last page']"] },
        { PdfToolbarItems.PageNumber, [".pdfv-page-input", ".pdfv-page-total"] },
        { PdfToolbarItems.Zoom, ["button[aria-label='Zoom in']", "button[aria-label='Zoom out']", ".pdfv-zoom-percent"] },
        { PdfToolbarItems.ZoomSelect, [".pdfv-zoom-select"] },
        { PdfToolbarItems.Rotate, ["button[aria-label='Rotate clockwise']", "button[aria-label='Rotate counter-clockwise']"] },
        { PdfToolbarItems.Find, ["button[aria-label='Find in document']"] },
        { PdfToolbarItems.Print, ["button[aria-label='Print']"] },
        { PdfToolbarItems.Download, ["button[aria-label='Download']"] },
        { PdfToolbarItems.Fullscreen, ["button[aria-label='Fullscreen']"] },
    };

    [Theory]
    [MemberData(nameof(ToolbarControls))]
    public void A_toolbar_flag_renders_only_its_own_controls(PdfToolbarItems flag, string[] selectors)
    {
        var only = Render<PdfViewer>(p => p.Add(x => x.Toolbar, flag));
        var without = Render<PdfViewer>(p => p.Add(x => x.Toolbar, PdfToolbarItems.All & ~flag));

        foreach (var selector in selectors)
        {
            Assert.NotEmpty(only.FindAll(selector));
            Assert.Empty(without.FindAll(selector));
        }

        var onlyControls = only.FindAll(".pdfv-toolbar button, .pdfv-toolbar input, .pdfv-toolbar select").Count;
        var expected = selectors.Count(s => s.StartsWith("button") || s is ".pdfv-page-input" or ".pdfv-zoom-select");
        Assert.Equal(expected, onlyControls);
    }

    [Fact]
    public void None_hides_the_toolbar_and_All_shows_every_control()
    {
        Assert.Empty(Render<PdfViewer>(p => p.Add(x => x.Toolbar, PdfToolbarItems.None)).FindAll(".pdfv-toolbar"));

        var all = Render<PdfViewer>();
        Assert.Equal(13, all.FindAll(".pdfv-toolbar button").Count);
        Assert.Single(all.FindAll(".pdfv-page-input"));
        Assert.Single(all.FindAll(".pdfv-zoom-select"));
    }

    [Fact]
    public void All_without_Print_hides_only_the_print_button()
    {
        var cut = Render<PdfViewer>(p => p.Add(x => x.Toolbar, PdfToolbarItems.All & ~PdfToolbarItems.Print));

        Assert.Empty(cut.FindAll("button[aria-label='Print']"));
        Assert.Single(cut.FindAll("button[aria-label='Download']"));
    }

    [Fact]
    public void Url_and_Data_together_are_a_caller_error()
    {
        var ex = Assert.ThrowsAny<Exception>(() => Render<PdfViewer>(p => p.Add(x => x.Url, "a.pdf").Add(x => x.Data, [1, 2, 3])));

        Assert.IsType<InvalidOperationException>(ex is AggregateException aggregate ? aggregate.InnerException : ex);
    }

    [Theory]
    [InlineData("page", 0)]
    [InlineData("width", 1)]
    [InlineData("height", 2)]
    public void Invalid_parameters_throw_at_the_boundary(string which, int _)
    {
        Assert.ThrowsAny<ArgumentException>(() => Render<PdfViewer>(p =>
        {
            switch (which)
            {
                case "page":
                    p.Add(x => x.Page, 0);
                    break;
                case "width":
                    p.Add(x => x.Width, "100%;background:red");
                    break;
                default:
                    p.Add(x => x.Height, " ");
                    break;
            }
        }));
    }

    [Fact]
    public async Task Without_a_source_the_viewer_shows_the_empty_state_and_does_not_load()
    {
        var cut = Render<PdfViewer>();
        await cut.WaitForAssertionAsync(() => Assert.NotNull(_js.Module.Controller));

        Assert.Contains("No document to show", cut.Markup);
        Assert.DoesNotContain(Controller.Calls, c => c.Method == "load");
    }

    [Fact]
    public async Task The_controller_loads_the_url_and_the_buttons_wait_for_the_document()
    {
        var cut = await MountAsync();

        var load = Assert.Single(Controller.ArgsOf("load"));
        Assert.Equal("files/sample.pdf", load[0]!.GetType().GetProperty("url")!.GetValue(load[0]));
        Assert.True(cut.Find("button[aria-label='Download']").HasAttribute("disabled"));
        Assert.Contains("Loading document", cut.Markup);

        await LoadedAsync(cut, _js.Module);

        Assert.False(cut.Find("button[aria-label='Download']").HasAttribute("disabled"));
        Assert.DoesNotContain("Loading document", cut.Markup);
    }

    [Fact]
    public async Task Loaded_shows_the_page_count_and_raises_OnLoaded()
    {
        PdfDocumentInfo? loaded = null;
        var cut = await MountAsync(p => p.Add(x => x.OnLoaded, (PdfDocumentInfo info) => loaded = info));

        await LoadedAsync(cut, _js.Module, pageCount: 12);

        Assert.Equal("12", cut.Find(".pdfv-page-count").TextContent);
        Assert.Equal(12, loaded?.PageCount);
        Assert.Equal("Sample", loaded?.Title);
    }

    [Fact]
    public async Task Page_events_update_the_bound_page_and_the_input()
    {
        var page = 1;
        PdfPageChangedEventArgs? args = null;
        var cut = await MountAsync(p => p
            .Bind(x => x.Page, page, value => page = value)
            .Add(x => x.OnPageChanged, (PdfPageChangedEventArgs e) => args = e));
        await LoadedAsync(cut, _js.Module);

        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnPageChanged(3, 1, 12));

        Assert.Equal(3, page);
        Assert.Equal(new PdfPageChangedEventArgs(3, 1, 12), args);
        Assert.Equal("3", cut.Find(".pdfv-page-input").GetAttribute("value"));
        Assert.DoesNotContain(Controller.Calls, c => c.Method == "setPage");
    }

    [Fact]
    public async Task Changing_the_Page_parameter_moves_the_document_once()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);

        cut.Render(p => p.Add(x => x.Page, 5));

        Assert.Equal(5, Assert.Single(Controller.ArgsOf("setPage"))[0]);
    }

    [Fact]
    public async Task Next_and_previous_buttons_ask_for_the_neighbouring_page()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);
        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnPageChanged(4, 1, 12));

        await cut.Find("button[aria-label='Next page']").ClickAsync();
        await cut.Find("button[aria-label='Previous page']").ClickAsync();

        Assert.Equal([5, 3], Controller.ArgsOf("setPage").Select(a => (int)a[0]!));
    }

    [Fact]
    public async Task Page_buttons_stop_at_the_ends()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module, pageCount: 3);

        Assert.True(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled"));
        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnPageChanged(3, 1, 3));
        Assert.True(cut.Find("button[aria-label='Next page']").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Typing_a_page_number_goes_to_that_page_and_clamps_to_the_page_count()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module, pageCount: 12);

        await cut.Find(".pdfv-page-input").ChangeAsync(new ChangeEventArgs { Value = "99" });

        Assert.Equal(12, Assert.Single(Controller.ArgsOf("setPage"))[0]);
    }

    [Fact]
    public async Task Zoom_in_steps_through_the_presets_from_the_current_scale()
    {
        PdfZoom? changed = null;
        var cut = await MountAsync(p => p.Add(x => x.ZoomChanged, (PdfZoom z) => changed = z));
        await LoadedAsync(cut, _js.Module);
        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnScaleChanged(1.0, null));

        Assert.Equal("100%", cut.Find(".pdfv-zoom-percent").TextContent);
        await cut.Find("button[aria-label='Zoom in']").ClickAsync();
        await cut.Find("button[aria-label='Zoom out']").ClickAsync();

        Assert.Equal(["1.25", "0.75"], Controller.ArgsOf("setZoom").Select(a => (string)a[0]!));
        Assert.Equal(PdfZoom.Percent(100), changed);
    }

    [Fact]
    public async Task A_named_zoom_reported_by_pdfjs_keeps_its_name_and_the_percent_follows_the_scale()
    {
        PdfZoomChangedEventArgs? args = null;
        var cut = await MountAsync(p => p.Add(x => x.OnZoomChanged, (PdfZoomChangedEventArgs e) => args = e));
        await LoadedAsync(cut, _js.Module);

        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnScaleChanged(1.2345, "page-width"));

        Assert.Equal(new PdfZoomChangedEventArgs(1.2345, PdfZoom.PageWidth), args);
        Assert.Equal("123%", cut.Find(".pdfv-zoom-percent").TextContent);
        Assert.Equal("page-width", cut.Find(".pdfv-zoom-select option[selected]").GetAttribute("value"));
    }

    [Fact]
    public async Task Choosing_a_zoom_in_the_select_sends_the_wire_value()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);

        await cut.Find(".pdfv-zoom-select").ChangeAsync(new ChangeEventArgs { Value = "page-fit" });

        Assert.Equal("page-fit", Assert.Single(Controller.ArgsOf("setZoom"))[0]);
    }

    [Fact]
    public async Task Rotating_turns_all_pages_by_90_degrees_each_time_and_wraps()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);

        await cut.Find("button[aria-label='Rotate clockwise']").ClickAsync();
        await cut.Find("button[aria-label='Rotate clockwise']").ClickAsync();
        await cut.Find("button[aria-label='Rotate counter-clockwise']").ClickAsync();
        await cut.Find("button[aria-label='Rotate counter-clockwise']").ClickAsync();
        await cut.Find("button[aria-label='Rotate counter-clockwise']").ClickAsync();

        Assert.Equal([90, 180, 90, 0, 270], Controller.ArgsOf("setRotation").Select(a => (int)a[0]!));
    }

    [Fact]
    public async Task The_thumbnail_toggle_opens_the_sidebar_and_tells_the_client()
    {
        var shown = false;
        var cut = await MountAsync(p => p.Bind(x => x.ShowThumbnails, shown, value => shown = value));
        await LoadedAsync(cut, _js.Module);

        await cut.Find("button[aria-label='Show or hide thumbnails']").ClickAsync();

        Assert.True(shown);
        Assert.Contains("pdfv-sidebar--open", cut.Find("aside").ClassList);
        Assert.Equal(true, Assert.Single(Controller.ArgsOf("setThumbnailsVisible"))[0]);
    }

    [Fact]
    public async Task Find_opens_the_bar_sends_the_query_and_shows_the_match_count()
    {
        PdfFindResult? result = null;
        var cut = await MountAsync(p => p.Add(x => x.OnFindResult, (PdfFindResult r) => result = r));
        await LoadedAsync(cut, _js.Module);

        await cut.InvokeAsync(() => cut.Instance.FindAsync("pdfjs", new PdfFindOptions { CaseSensitive = true }));
        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnFindResult("pdfjs", (int)PdfFindState.Found, 2, 5));

        var args = Assert.Single(Controller.ArgsOf("find"));
        Assert.Equal("pdfjs", args[0]);
        Assert.Equal(true, args[1]!.GetType().GetProperty("caseSensitive")!.GetValue(args[1]));
        Assert.Equal(new PdfFindResult("pdfjs", 2, 5, PdfFindState.Found), result);
        Assert.Equal("2 of 5 matches", cut.Find(".pdfv-find-status").TextContent);
    }

    [Fact]
    public async Task Find_reports_a_missing_phrase()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);
        await cut.Find("button[aria-label='Find in document']").ClickAsync();

        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnFindResult("zzz", (int)PdfFindState.NotFound, 0, 0));

        Assert.Equal("Phrase not found", cut.Find(".pdfv-find-status").TextContent);
    }

    [Fact]
    public async Task Closing_the_find_bar_clears_the_find()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);
        await cut.Find("button[aria-label='Find in document']").ClickAsync();

        await cut.Find("button[aria-label='Close find']").ClickAsync();

        Assert.Empty(cut.FindAll(".pdfv-findbar"));
        Assert.Single(Controller.ArgsOf("clearFind"));
    }

    [Fact]
    public async Task The_find_shortcut_opens_the_bar_only_when_Find_is_in_the_toolbar()
    {
        var withFind = await MountAsync();
        await LoadedAsync(withFind, _js.Module);
        await withFind.InvokeAsync(() => _js.Module.Callbacks!.OnShortcut("find"));
        Assert.Single(withFind.FindAll(".pdfv-findbar"));

        var withoutFind = Render<PdfViewer>(p => p.Add(x => x.Toolbar, PdfToolbarItems.All & ~PdfToolbarItems.Find));
        await withoutFind.InvokeAsync(() => _js.Module.Callbacks!.OnShortcut("find"));
        Assert.Empty(withoutFind.FindAll(".pdfv-findbar"));
        Assert.DoesNotContain("find", withoutFind.Find(".pdfv").GetAttribute("data-pdfv-shortcuts")!);
    }

    [Fact]
    public async Task An_error_replaces_the_document_with_a_message_and_raises_OnError()
    {
        PdfError? error = null;
        var cut = await MountAsync(p => p.Add(x => x.OnError, (PdfError e) => error = e));

        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnError((int)PdfErrorKind.LoadFailed, "Invalid PDF structure."));

        Assert.Equal(new PdfError(PdfErrorKind.LoadFailed, "Invalid PDF structure."), error);
        Assert.Contains("could not be loaded", cut.Find("[role=alert]").TextContent);
        Assert.Contains("Invalid PDF structure.", cut.Find("[role=alert]").TextContent);
    }

    [Fact]
    public async Task A_password_error_has_its_own_message()
    {
        var cut = await MountAsync();

        await cut.InvokeAsync(() => _js.Module.Callbacks!.OnError((int)PdfErrorKind.PasswordRequired, "No password given"));

        Assert.Contains("password protected", cut.Find("[role=alert]").TextContent);
    }

    [Fact]
    public async Task Labels_replace_the_english_text()
    {
        var cut = await MountAsync(p => p.Add(x => x.Labels, new PdfViewerLabels { Print = "Drucken", Loading = "Laden..." }));

        Assert.Single(cut.FindAll("button[aria-label='Drucken']"));
        Assert.Contains("Laden...", cut.Markup);
    }

    [Fact]
    public async Task A_new_url_loads_the_new_document_and_returns_to_the_loading_state()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);

        cut.Render(p => p.Add(x => x.Url, "files/short.pdf"));

        await cut.WaitForAssertionAsync(() => Assert.Equal(2, Controller.ArgsOf("load").Count()));
        Assert.Equal("files/short.pdf", Controller.ArgsOf("load").Last()[0]!.GetType().GetProperty("url")!.GetValue(Controller.ArgsOf("load").Last()[0]));
        Assert.Contains("Loading document", cut.Markup);
    }

    [Fact]
    public async Task Load_from_bytes_sends_the_bytes()
    {
        var cut = await MountAsync();
        byte[] bytes = [37, 80, 68, 70];

        await cut.InvokeAsync(() => cut.Instance.LoadAsync(bytes));

        var source = Controller.ArgsOf("load").Last()[0]!;
        Assert.Same(bytes, source.GetType().GetProperty("data")!.GetValue(source));
    }

    [Fact]
    public async Task Disposing_during_an_in_flight_load_releases_everything_without_throwing()
    {
        var release = new TaskCompletionSource();
        var cut = Render<PdfViewer>(p => p.Add(x => x.Url, "files/sample.pdf"));
        await cut.WaitForAssertionAsync(() => Assert.NotNull(_js.Module.Controller));
        Controller.Gate = method => method == "load" ? release.Task : Task.CompletedTask;
        cut.Render(p => p.Add(x => x.Url, "files/short.pdf"));
        await cut.WaitForAssertionAsync(() => Assert.Equal(2, Controller.ArgsOf("load").Count()));

        await cut.Instance.DisposeAsync();
        release.SetResult();
        await Task.Yield();

        Assert.True(Controller.Disposed);
        Assert.True(_js.Module.Disposed);
        Assert.Contains(Controller.Calls, c => c.Method == "dispose");
    }

    [Fact]
    public async Task Disposing_before_the_client_is_ready_disposes_the_client_when_it_arrives()
    {
        var gate = new TaskCompletionSource();
        _js.ImportGate = gate.Task;
        var cut = Render<PdfViewer>(p => p.Add(x => x.Url, "files/sample.pdf"));

        await cut.Instance.DisposeAsync();
        gate.SetResult();

        await cut.WaitForAssertionAsync(() => Assert.True(_js.Module.Disposed));
        Assert.True(_js.Module.Controller is null || _js.Module.Controller.Disposed);
        Assert.DoesNotContain(_js.Module.Controller?.Calls ?? [], c => c.Method == "load");
    }

    [Fact]
    public async Task Calls_after_disposal_are_ignored()
    {
        var cut = await MountAsync();
        await LoadedAsync(cut, _js.Module);
        var calls = Controller.Calls.Count;
        await cut.Instance.DisposeAsync();

        await cut.Instance.GoToPageAsync(3);

        Assert.Equal(calls + 1, Controller.Calls.Count);
        Assert.Equal("dispose", Controller.Calls[^1].Method);
    }
}
