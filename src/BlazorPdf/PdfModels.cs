namespace BlazorPdf;

/// <summary>Facts about a loaded document. Dates are ISO 8601 strings.</summary>
public sealed record PdfDocumentInfo(
    int PageCount,
    string? Title = null,
    string? Author = null,
    string? Subject = null,
    string? Keywords = null,
    string? Creator = null,
    string? Producer = null,
    string? CreationDate = null,
    string? ModificationDate = null,
    string? PdfVersion = null,
    long? FileSizeBytes = null);

/// <summary>Raised when the current page changes.</summary>
public sealed record PdfPageChangedEventArgs(int Page, int PreviousPage, int PageCount);

/// <summary>Raised when the scale changes. <see cref="ZoomValue"/> keeps a named mode such as page width.</summary>
public sealed record PdfZoomChangedEventArgs(double Scale, PdfZoom ZoomValue);

/// <summary>Options for a find.</summary>
public sealed record PdfFindOptions
{
    /// <summary>Match upper and lower case exactly.</summary>
    public bool CaseSensitive { get; init; }

    /// <summary>Match whole words only.</summary>
    public bool WholeWord { get; init; }

    /// <summary>Highlight every match, not just the current one.</summary>
    public bool HighlightAll { get; init; } = true;

    /// <summary>Treat accented letters as different from their base letters.</summary>
    public bool MatchDiacritics { get; init; }
}

/// <summary>The state of a find. <see cref="Current"/> is 1-based and 0 when there is no match.</summary>
public sealed record PdfFindResult(string Query, int Current, int Total, PdfFindState State);

/// <summary>A load failure.</summary>
public sealed record PdfError(PdfErrorKind Kind, string Message);
