using Robotron2084.Core;
using Robotron2084.Graphics;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>The attract page's border of Williams "W"s (ROM <c>$87D6</c> onward).</summary>
public sealed class WilliamsLogoBorderTests
{
    [Fact]
    public void AnotherWComesEveryFourArcadeFrames()
    {
        var williamsLogoBorder = NewBorder();

        TickArcadeFrames(williamsLogoBorder, 12);

        Assert.Equal(3, Count(williamsLogoBorder));
        Assert.Equal(6, PixelAt(williamsLogoBorder, 21, 0x0F));
        Assert.Equal(5, PixelAt(williamsLogoBorder, 37, 0x0F));
    }

    [Fact]
    public void ItFinishesAfterSevenHundredAndFourMovingFrames()
    {
        var williamsLogoBorder = NewBorder();

        TickArcadeFrames(williamsLogoBorder, 4 * 28 + 704 + 8);

        Assert.True(williamsLogoBorder.IsFinished());
    }

    [Fact]
    public void TheFirstWIsDrawnAtOnceInPaletteIndexSeven()
    {
        var williamsLogoBorder = NewBorder();

        TickArcadeFrames(williamsLogoBorder, 1);

        Assert.Equal(7, PixelAt(williamsLogoBorder, 5, 0x0F));
        Assert.Equal(1, Count(williamsLogoBorder));
    }

    [Fact]
    public void ThenSixWsMoveEveryArcadeFrame()
    {
        var williamsLogoBorder = NewBorder();
        TickArcadeFrames(williamsLogoBorder, 4 * 28 + 1); // the moving phase begins four frames after the 28th W

        var before = Count(williamsLogoBorder);
        TickArcadeFrames(williamsLogoBorder, 1);

        // Each move erases its palette index's W (nothing there for the first lap) and draws one, so the ring grows.
        Assert.True(Count(williamsLogoBorder) >= before);
        Assert.False(williamsLogoBorder.IsFinished());
    }

    [Fact]
    public void TheRingHasTwentyEightWsBeforeItStartsToMove()
    {
        var williamsLogoBorder = NewBorder();

        TickArcadeFrames(williamsLogoBorder, 4 * 27 + 1); // the 28th W is drawn on the 109th fiftieth of a second

        Assert.Equal(28, Count(williamsLogoBorder));
    }

    private static int Count(WilliamsLogoBorder williamsLogoBorder)
    {
        return williamsLogoBorder.Pixels.Count(pixel => pixel != 0);
    }

    /// <summary>A one-pixel stand-in for the W, so a test can find exactly where it was drawn.</summary>
    private static WilliamsLogoBorder NewBorder()
    {
        return new WilliamsLogoBorder(SpriteMask.CreateFromPixels(28, 27, [(0, 0)]));
    }

    private static byte PixelAt(WilliamsLogoBorder williamsLogoBorder, int column, int row)
    {
        return williamsLogoBorder.Pixels[row * WilliamsLogoBorder.Width + column * ScreenSize.ArcadePixelsPerByte];
    }

    private static void TickArcadeFrames(WilliamsLogoBorder williamsLogoBorder, int arcadeFrames)
    {
        // A fiftieth of a second is six clock units and a port tick five, so N frames take 6N/5 ticks, rounded up.
        var ticks = (ArcadeClock.ToClockUnits(arcadeFrames) + ArcadeClock.UnitsPerPortTick - 1) /
                    ArcadeClock.UnitsPerPortTick;
        for (var i = 0; i < ticks; i++)
            williamsLogoBorder.Tick();
    }
}
