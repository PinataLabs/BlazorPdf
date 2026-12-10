using Microsoft.JSInterop;

namespace BlazorPdf.Tests;

internal sealed class FakeJs : IJSRuntime
{
    public FakeModule Module { get; } = new();

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    /// <summary>Holds the module import until the task completes, to dispose the viewer before the client is ready.</summary>
    public Task? ImportGate { get; set; }

    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier != "import")
        {
            return default!;
        }

        if (ImportGate is not null)
        {
            await ImportGate;
        }

        return (TValue)(object)Module;
    }
}

internal sealed class FakeModule : IJSObjectReference
{
    public FakeController? Controller { get; private set; }

    public PdfViewerCallbacks? Callbacks { get; private set; }

    public bool Disposed { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        Assert.Equal("create", identifier);
        Callbacks = ((DotNetObjectReference<PdfViewerCallbacks>)args![1]!).Value;
        Controller = new FakeController();
        return new((TValue)(object)Controller);
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}

internal sealed class FakeController : IJSObjectReference
{
    private readonly List<(string Method, object?[] Args)> _calls = [];

    /// <summary>Holds a call until the task completes. It lets a test dispose or supersede while a call is in flight.</summary>
    public Func<string, Task>? Gate { get; set; }

    public bool Disposed { get; private set; }

    public IReadOnlyList<(string Method, object?[] Args)> Calls
    {
        get
        {
            lock (_calls)
            {
                return [.. _calls];
            }
        }
    }

    public IEnumerable<object?[]> ArgsOf(string method) => Calls.Where(c => c.Method == method).Select(c => c.Args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        lock (_calls)
        {
            _calls.Add((identifier, args ?? []));
        }

        if (Gate is not null)
        {
            await Gate(identifier);
        }

        return default!;
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
