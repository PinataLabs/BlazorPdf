using System.Globalization;

namespace BlazorPdf;

/// <summary>
/// A zoom level: one of the named fit modes or a fixed scale. The wire form is the string
/// that pdf.js accepts as <c>currentScaleValue</c>.
/// </summary>
public readonly record struct PdfZoom
{
    /// <summary>Smallest scale the viewer accepts (10 %).</summary>
    public const double MinScale = 0.1;

    /// <summary>Largest scale the viewer accepts (1000 %).</summary>
    public const double MaxScale = 10;

    private static readonly int[] PresetPercents = [25, 50, 75, 100, 125, 150, 200, 300, 400];

    private readonly string? _wire;

    private PdfZoom(string wire) => _wire = wire;

    /// <summary>The step table used by <see cref="StepIn"/> and <see cref="StepOut"/>, in percent.</summary>
    public static IReadOnlyList<int> Presets => PresetPercents;

    /// <summary>The page width, but never above 100 %. This is the default.</summary>
    public static PdfZoom Auto => default;

    /// <summary>Fit the page width to the viewer.</summary>
    public static PdfZoom PageWidth { get; } = new("page-width");

    /// <summary>Fit the whole page into the viewer.</summary>
    public static PdfZoom PageFit { get; } = new("page-fit");

    /// <summary>Show the page at its real size (100 %).</summary>
    public static PdfZoom ActualSize { get; } = new("page-actual");

    /// <summary>The pdf.js wire string: <c>auto</c>, <c>page-width</c>, <c>page-fit</c>, <c>page-actual</c> or a number such as <c>1.25</c>.</summary>
    public string Value => _wire ?? "auto";

    /// <summary>True for the four named modes, false for a fixed scale.</summary>
    public bool IsNamed => Scale is null;

    /// <summary>The fixed scale (1 = 100 %), or null for a named mode.</summary>
    public double? Scale => double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) ? scale : null;

    /// <summary>A fixed zoom in percent, from 10 to 1000.</summary>
    public static PdfZoom Percent(int percent) => FromScale(percent / 100.0);

    /// <summary>A fixed zoom as a scale, from 0.1 to 10.</summary>
    public static PdfZoom FromScale(double scale)
    {
        if (double.IsNaN(scale) || scale < MinScale || scale > MaxScale)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), scale, $"Scale must be between {MinScale} and {MaxScale}.");
        }

        return new PdfZoom(Math.Round(scale, 4).ToString("0.####", CultureInfo.InvariantCulture));
    }

    /// <summary>Parses a wire string. Returns false for anything pdf.js would not accept.</summary>
    public static bool TryParse(string? value, out PdfZoom zoom)
    {
        zoom = default;
        switch (value)
        {
            case "auto":
                return true;
            case "page-width":
                zoom = PageWidth;
                return true;
            case "page-fit":
                zoom = PageFit;
                return true;
            case "page-actual":
                zoom = ActualSize;
                return true;
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) && scale is >= MinScale and <= MaxScale)
        {
            zoom = FromScale(scale);
            return true;
        }

        return false;
    }

    /// <summary>The next larger step after <paramref name="currentScale"/>, capped at 1000 %.</summary>
    public static PdfZoom StepIn(double currentScale)
    {
        var percent = ToPercent(currentScale);
        foreach (var preset in PresetPercents)
        {
            if (preset > percent)
            {
                return Percent(preset);
            }
        }

        return Percent(Math.Min(percent + 100, (int)(MaxScale * 100)));
    }

    /// <summary>The next smaller step before <paramref name="currentScale"/>, floored at 10 %.</summary>
    public static PdfZoom StepOut(double currentScale)
    {
        var percent = ToPercent(currentScale);
        for (var i = PresetPercents.Length - 1; i >= 0; i--)
        {
            if (PresetPercents[i] < percent)
            {
                return Percent(PresetPercents[i]);
            }
        }

        return Percent((int)(MinScale * 100));
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    private static int ToPercent(double scale) => (int)Math.Round(scale * 100, MidpointRounding.AwayFromZero);
}
