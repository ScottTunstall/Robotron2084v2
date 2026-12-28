using Robotron2084.Core;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Core;

/// <summary>
///     Resolution invariants. These must hold at ANY PortPixelsPerArcadePixel, so the suite
///     stays green when the render scale is raised (ScreenSize is the single
///     source of truth). The 640 by 512 screen IS pinned — that is the screen the game draws.
///     PortPixelsPerArcadePixel is deliberately NOT pinned: it is the knob a resolution increase turns.
/// </summary>
public sealed class ScreenSizeTests
{
    [Fact]
    public void InternalResolution_DerivesFromScreenSizeInArcadePixels()
    {
        Assert.Equal(ScreenSize.WidthInArcadePixels * ScreenSize.PortPixelsPerArcadePixel, ScreenSize.Width);
        Assert.Equal(ScreenSize.HeightInArcadePixels * ScreenSize.PortPixelsPerArcadePixel, ScreenSize.Height);
    }

    [Fact]
    public void MaxIntegerScale_FitsThreeTimesThePlayfield_At3x()
    {
        Assert.Equal(3, ScreenSize.ComputeMaxIntegerScale(ScreenSize.Width * 3, ScreenSize.Height * 3));
    }

    [Fact]
    public void MaxIntegerScale_HeightLimitsWhenWidthHasRoom()
    {
        Assert.Equal(1, ScreenSize.ComputeMaxIntegerScale(ScreenSize.Width * 2, ScreenSize.Height));
    }

    [Theory]
    [InlineData(0, 100)] // degenerate width -> 1x
    [InlineData(100, 0)] // degenerate height -> 1x
    [InlineData(1, 1)] // tiny display -> 1x
    public void MaxIntegerScale_NeverDownscales(int width, int height)
    {
        Assert.Equal(1, ScreenSize.ComputeMaxIntegerScale(width, height));
    }

    [Fact]
    public void MaxIntegerScale_WidthLimitsWhenHeightHasRoom()
    {
        Assert.Equal(1, ScreenSize.ComputeMaxIntegerScale(ScreenSize.Width, ScreenSize.Height * 2));
    }

    [Fact]
    public void TheScreen_Is640By512()
    {
        Assert.Equal(640, ScreenSize.Width);
        Assert.Equal(512, ScreenSize.Height);
    }

    [Fact]
    public void TheScreen_HoldsTheArcadesScreenAndThePortsPages()
    {
        Assert.True(ScreenSize.WidthInArcadePixels >= HudLayout.ArcadeScreenWidth && ScreenSize.HeightInArcadePixels >= HudLayout.ArcadeScreenHeight);
        Assert.True(ScreenSize.WidthInArcadePixels >= PageLayout.PageWidth && ScreenSize.HeightInArcadePixels >= PageLayout.PageHeight);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(16)]
    public void ToPortPixelsFromArcadePixels_MultipliesArcadePixelsByPortPixelsPerArcadePixel(int arcadePixels)
    {
        Assert.Equal(arcadePixels * ScreenSize.PortPixelsPerArcadePixel,
            ScreenSize.ToPortPixelsFromArcadePixels(arcadePixels));
    }
}
