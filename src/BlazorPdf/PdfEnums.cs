namespace BlazorPdf;

/// <summary>Rotation of every page in the document. pdf.js applies one rotation to the whole document, not per page.</summary>
public enum PdfRotation
{
    /// <summary>No rotation.</summary>
    None = 0,

    /// <summary>90 degrees clockwise.</summary>
    Rotate90 = 90,

    /// <summary>180 degrees.</summary>
    Rotate180 = 180,

    /// <summary>270 degrees clockwise (90 counter-clockwise).</summary>
    Rotate270 = 270,
}

/// <summary>How pages are laid out when scrolling. Values match the pdf.js <c>ScrollMode</c> constants.</summary>
public enum PdfScrollMode
{
    /// <summary>Pages stack top to bottom.</summary>
    Vertical = 0,

    /// <summary>Pages sit side by side and scroll sideways.</summary>
    Horizontal = 1,

    /// <summary>Pages wrap into rows.</summary>
    Wrapped = 2,

    /// <summary>One page at a time.</summary>
    Page = 3,
}

/// <summary>How pages join into spreads. Values match the pdf.js <c>SpreadMode</c> constants.</summary>
public enum PdfSpreadMode
{
    /// <summary>One page per row.</summary>
    None = 0,

    /// <summary>Two pages per row, the first spread starts on an odd page.</summary>
    Odd = 1,

    /// <summary>Two pages per row, the first spread starts on an even page.</summary>
    Even = 2,
}

/// <summary>Colour scheme of the viewer chrome. The PDF pages themselves keep their own colours.</summary>
public enum PdfTheme
{
    /// <summary>Follow <c>prefers-color-scheme</c>.</summary>
    Auto,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark,
}

/// <summary>The toolbar controls. Combine flags to choose what renders. <see cref="None"/> hides the toolbar.</summary>
[Flags]
public enum PdfToolbarItems
{
    /// <summary>No toolbar.</summary>
    None = 0,

    /// <summary>The button that shows or hides the thumbnail sidebar.</summary>
    Thumbnails = 1 << 0,

    /// <summary>Previous and next page buttons.</summary>
    Navigation = 1 << 1,

    /// <summary>First and last page buttons.</summary>
    FirstLast = 1 << 2,

    /// <summary>The page number input and the "/ total" label.</summary>
    PageNumber = 1 << 3,

    /// <summary>Zoom in and zoom out buttons with the current percent.</summary>
    Zoom = 1 << 4,

    /// <summary>The zoom drop-down with the presets and fit modes.</summary>
    ZoomSelect = 1 << 5,

    /// <summary>Rotate clockwise and counter-clockwise buttons.</summary>
    Rotate = 1 << 6,

    /// <summary>The find button and find bar.</summary>
    Find = 1 << 7,

    /// <summary>The print button.</summary>
    Print = 1 << 8,

    /// <summary>The download button.</summary>
    Download = 1 << 9,

    /// <summary>The fullscreen button.</summary>
    Fullscreen = 1 << 10,

    /// <summary>Every control.</summary>
    All = Thumbnails | Navigation | FirstLast | PageNumber | Zoom | ZoomSelect | Rotate | Find | Print | Download | Fullscreen,
}

/// <summary>The kind of a <see cref="PdfError"/>.</summary>
public enum PdfErrorKind
{
    /// <summary>The file was missing, not a PDF, or could not be fetched.</summary>
    LoadFailed = 0,

    /// <summary>The PDF is encrypted and no password was given.</summary>
    PasswordRequired = 1,

    /// <summary>The PDF is encrypted and the password was wrong.</summary>
    InvalidPassword = 2,

    /// <summary>Any other failure.</summary>
    Unknown = 3,
}

/// <summary>The outcome of a find. Values match the pdf.js <c>FindState</c> constants.</summary>
public enum PdfFindState
{
    /// <summary>A match was found.</summary>
    Found = 0,

    /// <summary>There is no match.</summary>
    NotFound = 1,

    /// <summary>The search reached an end of the document and continued from the other end.</summary>
    Wrapped = 2,

    /// <summary>The search is still running.</summary>
    Pending = 3,
}
