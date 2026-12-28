using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Hud;
using Robotron2084.Palette;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     The playfield's geometry: the inner rectangle is the arcade's own playfield, where the ROM keeps everything, on the
///     arcade's screen wherever the port's screen puts it; the wall that encloses it is on screen; and the HUD row sits
///     above the wall.
/// </summary>
public sealed class PlayfieldLayoutTests
{
    private static readonly Rectangle Canvas = new(0, 0, ScreenSize.Width, ScreenSize.Height);

    /// <summary>How wide the ROM's playfield is, in arcade pixels: from column $07 up to the wall in column $90, two pixels a column.</summary>
    private const int RomPlayfieldWidth = (0x90 - 0x07) * 2;

    /// <summary>How tall the ROM's playfield is, in arcade pixels: from row $18 up to the wall in row $EB.</summary>
    private const int RomPlayfieldHeight = 0xEB - 0x18;

    [Fact]
    public void InnerBounds_IsTheArcadesOwnPlayfield_WhereTheRomPutsItOnTheArcadesScreen()
    {
        var innerBounds = PlayfieldLayout.GetInnerBounds();

        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(RomPlayfieldWidth), innerBounds.Width);
        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(RomPlayfieldHeight), innerBounds.Height);
        Assert.Equal(new Point(HudLayout.ToPortX(0x07 * 2), HudLayout.ToPortY(0x18)), innerBounds.Location);
        Assert.True(HudLayout.ArcadeScreen.GetPortBounds().Contains(innerBounds));
    }

    [Fact]
    public void ScoresAndMenRow_IsOnScreen()
    {
        var row = ArcadeHud.GetScoresAndLivesY(PlayfieldLayout.GetInnerBounds());

        Assert.True(row >= 0, $"the score and spare-lives row ({row}) must be on the canvas");
    }

    [Fact]
    public void Wall_IsOnScreen()
    {
        var playfieldWall = new PlayfieldWall(PlayfieldLayout.GetInnerBounds(), new WallColourCycle());

        Assert.True(Canvas.Contains(playfieldWall.GetOuterBounds()),
            $"the wall {playfieldWall.GetOuterBounds()} must lie inside the {Canvas} canvas");
    }

    /// <summary>
    ///     ROM <c>$3526</c>: the wall is columns <c>$06</c> and <c>$90</c>, and rows <c>$16</c> to <c>$17</c> and <c>$EB</c> to
    ///     <c>$EC</c>, so it is 2 arcade pixels thick all the way round.
    /// </summary>
    [Fact]
    public void TheWall_IsWhereTheArcadeDrawsIt()
    {
        var outer = new PlayfieldWall(PlayfieldLayout.GetInnerBounds(), new WallColourCycle()).GetOuterBounds();

        Assert.Equal(HudLayout.ToPortColumnX(0x06), outer.X);
        Assert.Equal(HudLayout.ToPortColumnX(0x91), outer.Right);
        Assert.Equal(HudLayout.ToPortY(0x16), outer.Y);
        Assert.Equal(HudLayout.ToPortY(0xED), outer.Bottom);
    }

    /// <summary>ROM <c>$180E</c>: the scores and the spare lives are drawn from row 14.</summary>
    [Fact]
    public void TheScores_AreOnTheArcadesRow()
    {
        Assert.Equal(HudLayout.ToPortY(14), ArcadeHud.GetScoresAndLivesY(PlayfieldLayout.GetInnerBounds()));
    }

    /// <summary>As on the arcade, one arcade pixel is left empty between the bottom wall and the wave message.</summary>
    [Fact]
    public void TheWaveMessage_IsOneArcadePixelBelowTheWall()
    {
        var wallBottom = PlayfieldLayout.GetInnerBounds().Bottom + PlayfieldWall.Thickness;

        Assert.Equal(
            wallBottom + ScreenSize.ToPortPixelsFromArcadePixels(1),
            HudLayout.ToPortY(HudLayout.HudWaveTextRow));
    }
}
