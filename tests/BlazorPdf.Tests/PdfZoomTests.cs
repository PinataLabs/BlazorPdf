namespace BlazorPdf.Tests;

public class PdfZoomTests
{
    [Theory]
    [InlineData("auto")]
    [InlineData("page-width")]
    [InlineData("page-fit")]
    [InlineData("page-actual")]
    [InlineData("1.25")]
    [InlineData("0.1")]
    [InlineData("10")]
    public void Wire_value_round_trips(string wire)
    {
        Assert.True(PdfZoom.TryParse(wire, out var zoom));
        Assert.Equal(wire, zoom.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("fit")]
    [InlineData("0.05")]
    [InlineData("11")]
    [InlineData("NaN")]
    public void Unknown_wire_values_are_rejected(string? wire)
    {
        Assert.False(PdfZoom.TryParse(wire, out _));
    }

    [Fact]
    public void Default_is_auto_and_equal_to_parsed_auto()
    {
        PdfZoom.TryParse("auto", out var parsed);
        Assert.Equal(PdfZoom.Auto, default);
        Assert.Equal(PdfZoom.Auto, parsed);
        Assert.True(PdfZoom.Auto.IsNamed);
    }

    [Fact]
    public void Percent_maps_to_the_scale_string()
    {
        Assert.Equal("1.25", PdfZoom.Percent(125).Value);
        Assert.Equal(1.25, PdfZoom.Percent(125).Scale);
        Assert.Equal(PdfZoom.FromScale(1), PdfZoom.Percent(100));
        Assert.Null(PdfZoom.PageFit.Scale);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(1001)]
    public void Percent_outside_the_range_throws(int percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PdfZoom.Percent(percent));
    }

    [Theory]
    [InlineData(0.1, 25)]
    [InlineData(0.25, 50)]
    [InlineData(0.9, 100)]
    [InlineData(1.0, 125)]
    [InlineData(1.23, 125)]
    [InlineData(1.25, 150)]
    [InlineData(3.0, 400)]
    [InlineData(4.0, 500)]
    [InlineData(9.5, 1000)]
    [InlineData(10, 1000)]
    public void StepIn_goes_to_the_next_preset_and_caps_at_1000(double scale, int expectedPercent)
    {
        Assert.Equal(PdfZoom.Percent(expectedPercent), PdfZoom.StepIn(scale));
    }

    [Theory]
    [InlineData(10, 400)]
    [InlineData(4.0, 300)]
    [InlineData(1.0, 75)]
    [InlineData(0.99, 75)]
    [InlineData(0.5, 25)]
    [InlineData(0.25, 10)]
    [InlineData(0.1, 10)]
    public void StepOut_goes_to_the_previous_preset_and_floors_at_10(double scale, int expectedPercent)
    {
        Assert.Equal(PdfZoom.Percent(expectedPercent), PdfZoom.StepOut(scale));
    }
}
