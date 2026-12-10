using Microsoft.AspNetCore.Components;

namespace BlazorPdf;

/// <summary>Stroke icons on a 24 by 24 grid, drawn with <c>currentColor</c>.</summary>
internal static class PdfIcons
{
    public static readonly MarkupString Sidebar = new("<rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"2\"/><path d=\"M9 3v18\"/>");
    public static readonly MarkupString ChevronUp = new("<path d=\"m18 15-6-6-6 6\"/>");
    public static readonly MarkupString ChevronDown = new("<path d=\"m6 9 6 6 6-6\"/>");
    public static readonly MarkupString ChevronsUp = new("<path d=\"M17 11l-5-5-5 5M17 18l-5-5-5 5\"/>");
    public static readonly MarkupString ChevronsDown = new("<path d=\"M7 6l5 5 5-5M7 13l5 5 5-5\"/>");
    public static readonly MarkupString Minus = new("<path d=\"M5 12h14\"/>");
    public static readonly MarkupString Plus = new("<path d=\"M12 5v14M5 12h14\"/>");
    public static readonly MarkupString RotateCw = new("<path d=\"M21 12a9 9 0 1 1-9-9c2.52 0 4.93 1 6.74 2.74L21 8\"/><path d=\"M21 3v5h-5\"/>");
    public static readonly MarkupString RotateCcw = new("<path d=\"M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8\"/><path d=\"M3 3v5h5\"/>");
    public static readonly MarkupString Search = new("<circle cx=\"11\" cy=\"11\" r=\"8\"/><path d=\"m21 21-4.3-4.3\"/>");
    public static readonly MarkupString Printer = new("<path d=\"M6 9V2h12v7\"/><path d=\"M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2\"/><rect x=\"6\" y=\"14\" width=\"12\" height=\"8\"/>");
    public static readonly MarkupString Download = new("<path d=\"M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4\"/><path d=\"m7 10 5 5 5-5\"/><path d=\"M12 15V3\"/>");
    public static readonly MarkupString Maximize = new("<path d=\"M8 3H5a2 2 0 0 0-2 2v3M21 8V5a2 2 0 0 0-2-2h-3M3 16v3a2 2 0 0 0 2 2h3M16 21h3a2 2 0 0 0 2-2v-3\"/>");
    public static readonly MarkupString Close = new("<path d=\"M18 6 6 18M6 6l12 12\"/>");
    public static readonly MarkupString Alert = new("<circle cx=\"12\" cy=\"12\" r=\"10\"/><path d=\"M12 8v4M12 16h.01\"/>");
    public static readonly MarkupString File = new("<path d=\"M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z\"/><path d=\"M14 2v6h6\"/>");
}
