namespace BlazorPdf;

/// <summary>Every visible or spoken string of the viewer. Replace the English defaults to localise it.</summary>
public sealed class PdfViewerLabels
{
    /// <summary>Name of the toolbar for screen readers.</summary>
    public string Toolbar { get; init; } = "PDF viewer toolbar";

    /// <summary>Tooltip of the thumbnails toggle.</summary>
    public string ToggleThumbnails { get; init; } = "Show or hide thumbnails";

    /// <summary>Name of the thumbnail sidebar.</summary>
    public string Thumbnails { get; init; } = "Page thumbnails";

    /// <summary>Tooltip of the first-page button.</summary>
    public string FirstPage { get; init; } = "First page";

    /// <summary>Tooltip of the previous-page button.</summary>
    public string PreviousPage { get; init; } = "Previous page";

    /// <summary>Tooltip of the next-page button.</summary>
    public string NextPage { get; init; } = "Next page";

    /// <summary>Tooltip of the last-page button.</summary>
    public string LastPage { get; init; } = "Last page";

    /// <summary>Name of the page number input.</summary>
    public string PageNumber { get; init; } = "Page number";

    /// <summary>Tooltip of the zoom-out button.</summary>
    public string ZoomOut { get; init; } = "Zoom out";

    /// <summary>Tooltip of the zoom-in button.</summary>
    public string ZoomIn { get; init; } = "Zoom in";

    /// <summary>Name of the zoom drop-down.</summary>
    public string ZoomSelect { get; init; } = "Zoom";

    /// <summary>Drop-down text for <see cref="PdfZoom.Auto"/>.</summary>
    public string ZoomAuto { get; init; } = "Automatic zoom";

    /// <summary>Drop-down text for <see cref="PdfZoom.PageWidth"/>.</summary>
    public string ZoomPageWidth { get; init; } = "Page width";

    /// <summary>Drop-down text for <see cref="PdfZoom.PageFit"/>.</summary>
    public string ZoomPageFit { get; init; } = "Page fit";

    /// <summary>Drop-down text for <see cref="PdfZoom.ActualSize"/>.</summary>
    public string ZoomActualSize { get; init; } = "Actual size";

    /// <summary>Tooltip of the rotate-clockwise button.</summary>
    public string RotateClockwise { get; init; } = "Rotate clockwise";

    /// <summary>Tooltip of the rotate-counter-clockwise button.</summary>
    public string RotateCounterClockwise { get; init; } = "Rotate counter-clockwise";

    /// <summary>Tooltip of the find button.</summary>
    public string Find { get; init; } = "Find in document";

    /// <summary>Placeholder of the find input.</summary>
    public string FindPlaceholder { get; init; } = "Find in document";

    /// <summary>Tooltip of the previous-match button.</summary>
    public string FindPrevious { get; init; } = "Previous match";

    /// <summary>Tooltip of the next-match button.</summary>
    public string FindNext { get; init; } = "Next match";

    /// <summary>Tooltip of the button that closes the find bar.</summary>
    public string FindClose { get; init; } = "Close find";

    /// <summary>Text of the match-case option.</summary>
    public string FindMatchCase { get; init; } = "Match case";

    /// <summary>Text of the whole-word option.</summary>
    public string FindWholeWord { get; init; } = "Whole word";

    /// <summary>Text of the highlight-all option.</summary>
    public string FindHighlightAll { get; init; } = "Highlight all";

    /// <summary>Text of the match-diacritics option.</summary>
    public string FindMatchDiacritics { get; init; } = "Diacritics";

    /// <summary>Match count. <c>{0}</c> is the current match and <c>{1}</c> the total.</summary>
    public string FindMatchCount { get; init; } = "{0} of {1} matches";

    /// <summary>Shown when nothing matches.</summary>
    public string FindNotFound { get; init; } = "Phrase not found";

    /// <summary>Shown while the search runs.</summary>
    public string FindPending { get; init; } = "Searching...";

    /// <summary>Shown when the search wrapped around.</summary>
    public string FindWrapped { get; init; } = "Search continued from the other end";

    /// <summary>Tooltip of the print button.</summary>
    public string Print { get; init; } = "Print";

    /// <summary>Tooltip of the download button.</summary>
    public string Download { get; init; } = "Download";

    /// <summary>Tooltip of the fullscreen button.</summary>
    public string Fullscreen { get; init; } = "Fullscreen";

    /// <summary>Shown while a document loads.</summary>
    public string Loading { get; init; } = "Loading document...";

    /// <summary>Shown when no source is set.</summary>
    public string NoDocument { get; init; } = "No document to show";

    /// <summary>Shown for <see cref="PdfErrorKind.PasswordRequired"/>.</summary>
    public string PasswordRequired { get; init; } = "This document is password protected.";

    /// <summary>Shown for <see cref="PdfErrorKind.InvalidPassword"/>.</summary>
    public string InvalidPassword { get; init; } = "The password is not correct.";

    /// <summary>Shown for any other load failure. <c>{0}</c> is the error message.</summary>
    public string LoadFailed { get; init; } = "The document could not be loaded. {0}";
}
