using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>
///     The ROM's wave-complete tunnel (`DRAW_COLOUR_CYCLING_TUNNEL_EFFECT` $5703 and
///     `DRAW_RECTANGULAR_PART_OF_TUNNEL` $5A11 — notes §78.2, §79): it EXPANDS from a thin
///     line at the screen's centre to its corners, two rings a frame, cycling a packed
///     colour pair once per ring, then walks the whole thing again in black to clear it.
/// </summary>
public sealed class TunnelEffectTests
{
    /// <summary>Port ticks for one task pass on the clock-unit clock (notes §83).</summary>
    private static int TicksPerPass => (TunnelEffect.PassClockUnits + 4) / 5;

    [Fact]
    public void EachPassDrawsTwoRingsAndStepsTheCornersOut()
    {
        // $572D seeds the counter with 2, and $5756/$575A step the top-left one COLUMN left
        // and TWO ROWS up, the bottom-right one column right and two rows down.
        var tunnelEffect = new TunnelEffect();

        Ticks(tunnelEffect, TicksPerPass); // exactly one pass

        Assert.Equal(TunnelEffect.RingsPerPass, tunnelEffect.RingsDrawn);
        Assert.Equal((0x39, 0x7C, 0x5C, 0x86), tunnelEffect.Corners);
        Assert.Equal(0xAB, tunnelEffect.PackedColourPair); // $EF -> $CD -> $AB, one step per ring
    }

    [Fact]
    public void EveryArcadeRowAndPixelGetsItsOwnWholePortPixelSoNothingLeavesASeam()
    {
        // The ring's edges are ONE ROM pixel thick and the walk lays its bands two rows apart, so
        // the rows have to TILE: each row's span must run to the next row's first pixel. Rounding
        // each row down to a whole pixel instead left a black line between every band and made
        // the inner rings read as thin outlines (notes §84/§85).
        for (var row = 0; row < 256; row++)
            Assert.True(TunnelEffect.GetRowY(row + 1) > TunnelEffect.GetRowY(row),
                $"row {row} must be at least one port pixel tall");

        for (var pixel = 0; pixel < 304; pixel++)
            Assert.True(TunnelEffect.ToPixelX(pixel + 1) > TunnelEffect.ToPixelX(pixel),
                $"ROM pixel {pixel} must be at least one port pixel wide");

        // The ROM's 256 rows and 304 pixels fill the arcade's screen, wherever the port's screen puts it, and no more.
        var arcadeScreen = HudLayout.ArcadeScreen.GetPortBounds();
        Assert.Equal(arcadeScreen.Top, TunnelEffect.GetRowY(0));
        Assert.Equal(arcadeScreen.Bottom, TunnelEffect.GetRowY(256));
        Assert.Equal(arcadeScreen.Left, TunnelEffect.ToPixelX(0));
        Assert.Equal(arcadeScreen.Right, TunnelEffect.ToPixelX(304));
    }

    [Fact]
    public void EveryColourTheRingDrawsWithIsAValidPaletteIndex()
    {
        // The first cut passed the ROM's `(colour0 << 4) | colour1` — a BLITTER PLANE MASK,
        // 0-255 — straight to the palette, so a wave clear threw on palette index 239 and the game
        // ended. Assert the whole chain stays inside 0-15.
        var pair = 0xEF;
        for (var i = 0; i < 200; i++)
        {
            var (colour0, colour1) = TunnelEffect.GetColourPaletteIndices(pair);
            Assert.InRange(colour0, 0, 15);
            Assert.InRange(colour1, 0, 15);

            pair = TunnelEffect.NextPair(pair);
            if (pair == 0)
                break; // the erase pass draws in black
        }
    }

    [Fact]
    public void EveryRingStaysOnScreenSoTheAreaFillsUp()
    {
        // The ROM never erases the rings it has passed — each pass leaves one more behind, two
        // pixels apart, and by the end the walk has covered the whole area. Drawing only the
        // CURRENT ring left a handful of small rectangles instead.
        var tunnelEffect = new TunnelEffect();

        Ticks(tunnelEffect, TicksPerPass); // two rings
        Ticks(tunnelEffect, TicksPerPass); // four

        Assert.Equal(4, tunnelEffect.RingsDrawn);
        Assert.Equal(4, tunnelEffect.GetRingsRetained()); // nothing has been discarded

        // The rings keep growing until the outward walk covers the screen: the last ring of the
        // colouring pass starts at $0616 (column 6, row 22) and ends on the screen's own edges.
        var guard = 0;
        while (!tunnelEffect.IsErasing() && guard++ < 1000)
            tunnelEffect.Update();

        Assert.Equal(54, tunnelEffect.GetRingsRetained()); // every coloured ring is still there
        var (left, top, right, bottom) = tunnelEffect.GetOutermostRing();

        Assert.Equal(0x06, left);
        Assert.Equal(0x16, top);
        Assert.Equal(0x8F, right); // column 143 — the right edge
        Assert.Equal(0xEC, bottom); // row 236 — the bottom edge
    }

    [Fact]
    public void TheBlackPassEasesInAndKeepsTheColourAtBlack()
    {
        // $5767: `CLRA / BRA $5710` — the erase pass restarts at the outer corners with the
        // colour forced to 0, and $5734's `TSTA / BEQ` leaves it there.
        var tunnelEffect = new TunnelEffect();

        var guard = 0;
        while (!tunnelEffect.IsErasing() && guard++ < 500)
            tunnelEffect.Update();

        Assert.True(tunnelEffect.IsErasing());
        Assert.Equal(0, tunnelEffect.PackedColourPair);
        Assert.Equal((0x3B, 0x80, 0x5A, 0x82), tunnelEffect.Corners); // back to the outermost ring

        tunnelEffect.Update();
        Assert.Equal(0, tunnelEffect.PackedColourPair); // still black — the pair never advances again
    }

    [Fact]
    public void TheColourPairFollowsTheRomsChain()
    {
        // $5737: $12 -> $EF, $573F: $F1 -> $DE, $5747: $23 -> $F1, else $574F: `SUBA #$22`.
        Assert.Equal(0xEF, TunnelEffect.NextPair(0x12));
        Assert.Equal(0xDE, TunnelEffect.NextPair(0xF1));
        Assert.Equal(0xF1, TunnelEffect.NextPair(0x23));

        Assert.Equal(0xCD, TunnelEffect.NextPair(0xEF));
        Assert.Equal(0xAB, TunnelEffect.NextPair(0xCD));

        // The chain only ever visits the pairs the ROM lists, wrapping rather than running
        // into a negative nibble.
        var pair = 0xEF;
        for (var i = 0; i < 64; i++)
        {
            pair = TunnelEffect.NextPair(pair);
            Assert.InRange(pair, 0x00, 0xFF);
        }
    }

    [Fact]
    public void TheTunnelFinishesAfterTheBlackPass()
    {
        // 53 rings of steps to reach $0616 (column 6, row 22), plus the ring drawn at the
        // start and at the middle: 54 rings a phase, so 108 draws over 54 frames.
        var tunnelEffect = new TunnelEffect();

        var guard = 0;
        while (!tunnelEffect.IsFinished && guard++ < 500)
            tunnelEffect.Update();

        Assert.True(tunnelEffect.IsFinished, "the tunnel must finish");
        Assert.Equal(108, tunnelEffect.RingsDrawn);
    }

    [Fact]
    public void TheTunnelStartsAsACentreLineWithTheFirstColourPair()
    {
        // $570E: `LDA #$EF`, $5710: `LDX #$3B80`, $5713: `LDY #$5A82`.
        var tunnelEffect = new TunnelEffect();

        Assert.Equal((0x3B, 0x80, 0x5A, 0x82), tunnelEffect.Corners);
        Assert.Equal(0xEF, tunnelEffect.PackedColourPair);
        Assert.False(tunnelEffect.IsFinished);
    }

    [Fact]
    public void TheWholeEffectLastsOnePhraseOfTheWaveEndMusic()
    {
        // The wave-complete screen is timed by the tunnel, and the board loops the wave-end music
        // every 183 port ticks (3.05 s, measured through the emulated board — notes §128), so the
        // 54 passes at PassClockUnits must land on or just past that: the music is never cut
        // mid-phrase (notes §83's "~2 s" was a floor).
        var tunnelEffect = new TunnelEffect();

        var ticks = 0;
        while (!tunnelEffect.IsFinished && ticks < 1000)
        {
            tunnelEffect.Update();
            ticks++;
        }

        Assert.True(tunnelEffect.IsFinished);
        Assert.InRange(ticks, 180, 190); // one phrase of the wave-end music
        Assert.InRange(ticks / 60.0, 3.0, 3.2);
    }

    /// <summary>Ticks the effect the way the game does — one call a tick — for <paramref name="ticks" /> ticks.</summary>
    private static void Ticks(TunnelEffect tunnelEffect, int ticks)
    {
        for (var i = 0; i < ticks; i++)
            tunnelEffect.Update();
    }
}
