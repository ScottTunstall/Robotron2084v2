using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>
///     The window fit: the canvas is drawn at ONE scale for both axes, centred with black bars, at any
///     client size — including one smaller than the canvas — and the fit modes differ only in how
///     the scale is chosen. These are invariants, not 2x numbers, so they hold at any PortPixelsPerArcadePixel.
/// </summary>
public sealed class PresentationTests
{
    /// <summary>How thick the wall above the playfield is, in arcade pixels.</summary>
    private const int WallRows = 2;

    /// <summary>Client areas to check: a 1920 by 1200 screen, the classics, cramped, tiny and empty.</summary>
    public static TheoryData<int, int> ClientAreas()
    {
        return new TheoryData<int, int>
        {
            { 1920, 1200 },
            { 1920, 1080 },
            { 2560, 1440 },
            { 1366, 768 },
            { 1024, 768 },
            { 800, 600 },
            { 640, 400 },
            { 400, 640 },
            { 100, 100 },
            { 1, 1 },
            { 0, 0 },
            { -5, 7 }
        };
    }

    [Fact]
    public void BothModesAgreeWhenTheScreenIsAWholeMultiple()
    {
        // Three canvases exactly: the whole multiple and the exact fraction are the same fit.
        const int width = ScreenSize.Width * 3;
        const int height = ScreenSize.Height * 3;

        Assert.Equal(3f, Presentation.GetScale(width, height, ScaleMode.Integer));
        Assert.Equal(
            Presentation.CanvasDestination(width, height, ScaleMode.Integer),
            Presentation.CanvasDestination(width, height, ScaleMode.Fill));
    }

    [Theory]
    [MemberData(nameof(ClientAreas))]
    public void CanvasIsDrawableCentredAndNeverStretched(int width, int height)
    {
        foreach (var mode in new[] { ScaleMode.Integer, ScaleMode.Fill, ScaleMode.FillTrimmed })
        {
            var canvas = Presentation.CanvasDestination(width, height, mode);

            Assert.True(canvas.Width >= 1 && canvas.Height >= 1, "a canvas is always drawable");

            var leftBar = canvas.X;
            var rightBar = width - (canvas.X + canvas.Width);
            var topBar = canvas.Y;
            var bottomBar = height - (canvas.Y + canvas.Height);
            Assert.True(Math.Abs(leftBar - rightBar) <= 1,
                $"{width}x{height} {mode}: side bars differ ({leftBar}/{rightBar})");
            Assert.True(Math.Abs(topBar - bottomBar) <= 1,
                $"{width}x{height} {mode}: top/bottom bars differ ({topBar}/{bottomBar})");

            // The drawn shape IS the canvas's shape, within a pixel of rounding: one scale, both axes.
            var shapeError = Math.Abs((long)canvas.Width * ScreenSize.Height - (long)canvas.Height * ScreenSize.Width);
            Assert.True(shapeError <= ScreenSize.Width * ScreenSize.Height / 100,
                $"{width}x{height} {mode}: the canvas was stretched ({canvas.Width}x{canvas.Height})");
        }
    }

    [Theory]
    [MemberData(nameof(ClientAreas))]
    public void FillModeUsesTheWholeOfTheLimitingAxis(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return; // the empty client area is covered by the centring test

        var canvas = Presentation.CanvasDestination(width, height, ScaleMode.Fill);
        var widthLimited = (long)width * ScreenSize.Height <= (long)height * ScreenSize.Width;

        // Rounded to whole pixels, so the filled axis can fall one short.
        if (widthLimited)
            Assert.InRange(canvas.Width, width - 1, width);
        else
            Assert.InRange(canvas.Height, height - 1, height);
    }

    [Theory]
    [MemberData(nameof(ClientAreas))]
    public void IntegerModeIsAWholeMultipleAndTheLargestOneThatFits(int width, int height)
    {
        var scale = Presentation.GetScale(width, height, ScaleMode.Integer);

        Assert.True(scale >= 1f, "the canvas is never scaled below 1x");
        Assert.Equal(MathF.Floor(scale), scale);
        Assert.False(Fits((int)scale + 1, width, height),
            $"scale {(int)scale + 1} would also have fitted {width}x{height}");
    }

    [Fact]
    public void IntegerModeLetterboxesWhereFillModeWouldFitExactly()
    {
        // A client area of the canvas's own shape, one and a half times its size: the exact fraction fills it,
        // while the whole multiple leaves bars, since one and a half is not a whole multiple.
        var clientWidth = ScreenSize.Width * 3 / 2;
        var clientHeight = ScreenSize.Height * 3 / 2;
        var fill = Presentation.CanvasDestination(clientWidth, clientHeight, ScaleMode.Fill);
        Assert.Equal(new Rectangle(0, 0, clientWidth, clientHeight), fill);

        var whole = ScreenSize.ComputeMaxIntegerScale(clientWidth, clientHeight);
        var integer = Presentation.CanvasDestination(clientWidth, clientHeight, ScaleMode.Integer);
        Assert.Equal(whole * ScreenSize.Width, integer.Width);
        Assert.Equal(whole * ScreenSize.Height, integer.Height);

        // 1280x720 does NOT share the canvas's shape: the whole multiple may then overflow the
        // client area (which crops the canvas) while the exact fraction always fits inside it.
        var cropped = Presentation.CanvasDestination(1280, 720, ScaleMode.Integer);
        Assert.True(cropped.Width >= ScreenSize.Width && cropped.Height >= ScreenSize.Height);

        var squashedFill = Presentation.CanvasDestination(1280, 720, ScaleMode.Fill);
        Assert.InRange(squashedFill.Width, 1, 1280);
        Assert.InRange(squashedFill.Height, 1, 720);
    }

    [Theory]
    [InlineData(3440, 1440)]
    [InlineData(1920, 1080)]
    [InlineData(1920, 1200)]
    public void FillTrimmedMode_IsBiggerOnAWideMonitor_WithNothingButTheEmptyRowsCutOff(int width, int height)
    {
        const int smallTextRows = 5;
        var scale = Presentation.GetScale(width, height, ScaleMode.FillTrimmed);
        var canvas = Presentation.CanvasDestination(width, height, ScaleMode.FillTrimmed);
        var scoreRowTop = PlayfieldLayout.GetInnerBounds().Top - ScreenSize.ToPortPixelsFromArcadePixels(
            WallRows + HudLayout.HudRowAboveWallPixels);
        var waveTextBottom = HudLayout.ToPortY(HudLayout.HudWaveTextRow + smallTextRows);

        Assert.InRange(scale / Presentation.GetScale(width, height, ScaleMode.Fill), 1.1f, 1.11f);
        Assert.InRange(canvas.Width, 1, width);
        Assert.True(canvas.Y + (scoreRowTop * scale) >= 0, "the score is cut off");
        Assert.True(canvas.Y + (waveTextBottom * scale) <= height, "the wave number is cut off");
        Assert.True(canvas.Y + (HudLayout.ToPortY(HudLayout.EmptyEdgeRows) * scale) >= -1, "more than the empty rows is cut off");
    }

    [Theory]
    [InlineData(1280, 1024)]
    [InlineData(1200, 1920)]
    public void FillTrimmedMode_IsTheSameAsFill_WhenTheWidthIsTheLimit(int width, int height)
    {
        Assert.Equal(Presentation.CanvasDestination(width, height, ScaleMode.Fill),
            Presentation.CanvasDestination(width, height, ScaleMode.FillTrimmed));
    }

    private static bool Fits(int scale, int width, int height)
    {
        return ScreenSize.Width * scale <= width && ScreenSize.Height * scale <= height;
    }
}
