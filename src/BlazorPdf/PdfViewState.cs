namespace BlazorPdf;

internal abstract record PdfLoadState
{
    private PdfLoadState()
    {
    }

    public sealed record Empty : PdfLoadState;

    public sealed record Loading(double? Progress = null) : PdfLoadState;

    public sealed record Loaded(PdfDocumentInfo Info) : PdfLoadState;

    public sealed record Failed(PdfError Error) : PdfLoadState;
}

internal abstract record PdfSource
{
    private PdfSource()
    {
    }

    public sealed record FromUrl(string Url) : PdfSource;

    public sealed record FromBytes(byte[] Data) : PdfSource;
}

internal sealed record PdfViewState
{
    public PdfLoadState Load { get; init; } = new PdfLoadState.Empty();

    public int Page { get; init; } = 1;

    public int PageCount => Load is PdfLoadState.Loaded loaded ? loaded.Info.PageCount : 0;

    public double Scale { get; init; } = 1;

    public PdfZoom Zoom { get; init; }

    public PdfRotation Rotation { get; init; }

    public bool ThumbnailsOpen { get; init; }

    public bool FindOpen { get; init; }

    public string FindQuery { get; init; } = "";

    public PdfFindOptions FindOptions { get; init; } = new();

    public PdfFindResult? FindResult { get; init; }

    public bool IsLoaded => Load is PdfLoadState.Loaded;
}
