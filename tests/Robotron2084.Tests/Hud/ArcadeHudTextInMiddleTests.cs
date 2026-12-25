using Microsoft.Xna.Framework;
using Robotron2084.Hud;
using Robotron2084.Playfield;
using Xunit;

namespace Robotron2084.Tests.Hud;

/// <summary>A line in the large font goes in the exact middle of an area. Port only: the PAUSED banner uses it.</summary>
public sealed class ArcadeHudTextInMiddleTests
{
    /// <summary>The measured width of PAUSED in the large font, in arcade pixels: six letters that each move on by 7.</summary>
    private const int PausedWidth = 42;

    /// <summary>How tall the large font's letters are, in arcade pixels.</summary>
    private const int LetterHeight = 6;

    /// <summary>The size of the part of PAUSED that shows, in port pixels: 40 by 6 arcade pixels, without the blank at its end.</summary>
    private static readonly Point PausedVisibleSize = new(80, 12);

    [Fact]
    public void Paused_IsInTheMiddleOfThePlayfield()
    {
        var bounds = PlayfieldLayout.GetInnerBounds();

        var position = ArcadeHud.GetLargeTextPositionInMiddle(bounds, PausedWidth, LetterHeight);

        Assert.Equal(bounds.Center, new Rectangle(position, PausedVisibleSize).Center);
    }

    [Fact]
    public void AnAreaThatDoesNotStartAtTheCorner_StillHasTheLineInItsOwnMiddle()
    {
        var bounds = new Rectangle(100, 60, 200, 100);

        var position = ArcadeHud.GetLargeTextPositionInMiddle(bounds, PausedWidth, LetterHeight);

        Assert.Equal(bounds.Center, new Rectangle(position, PausedVisibleSize).Center);
    }
}
