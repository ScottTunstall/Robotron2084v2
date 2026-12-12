using Robotron2084.Palette;
using Xunit;

namespace Robotron2084.Tests.Palette;

/// <summary>
///     The ROM's colour-cycling palette for the wave-complete tunnel (notes §86): twelve ramp
///     tables that live beside the walker's task data at $576D, fifteen values of one written
///     into palette indices 1-15, one palette index blacked in each group of five, and the window slid on
///     one value a pass. This is what makes the arcade's tunnel read as thick bars with dark
///     seams instead of fifteen thin stripes.
/// </summary>
public sealed class TunnelPaletteTests
{
    [Fact]
    public void EachPassSlidesTheWindowOneValueAndWalksTheBlackPaletteIndexDown()
    {
        // $59D2: the stored pointer — the window's first value — goes up ONE a pass, and
        // $59F2's `DECA / CMPA #$05 / BCS` walks the black offset 4,3,2,1,0,4...
        var tunnelPalette = new TunnelPalette(new Random(3));
        tunnelPalette.Start();

        var pointer = tunnelPalette.WindowStartIndex;
        Assert.Equal(4, tunnelPalette.BlackOffset);

        tunnelPalette.Advance();
        Assert.Equal(pointer + 1, tunnelPalette.WindowStartIndex);
        Assert.Equal(3, tunnelPalette.BlackOffset);

        for (var i = 0; i < 3; i++)
            tunnelPalette.Advance();

        Assert.Equal(0, tunnelPalette.BlackOffset);

        tunnelPalette.Advance();
        Assert.Equal(4, tunnelPalette.BlackOffset); // 0 wraps back to 4, never to 5
        Assert.Equal(pointer + 5, tunnelPalette.WindowStartIndex);
    }

    [Fact]
    public void FillingThePaletteBlacksExactlyOnePaletteIndexInEachGroupOfFive()
    {
        // $59F0-$5A07: `LDB #$00` then `STB A,X` at $9801+A, $9806+A, $980B+A with `LEAX $0005,X`
        // — one black palette index per five, which is the dark seam the arcade reference shows every
        // five rows (the walk leaves one palette index per row).
        var gamePalette = new GamePalette();
        var tunnelPalette = new TunnelPalette(new Random(1));
        tunnelPalette.Start();
        tunnelPalette.Apply(gamePalette);

        for (var group = 0; group < 3; group++)
        {
            var first = TunnelPalette.FirstPaletteIndex + group * 5;
            var blacks = 0;
            for (var paletteIndex = first; paletteIndex < first + 5; paletteIndex++)
                if (gamePalette.GetPaletteIndexValue(paletteIndex) == 0x00)
                    blacks++;

            Assert.Equal(1, blacks);
        }

        // Palette index 0 is not part of the ramp (the ROM starts at $9801) and is left alone.
        Assert.Equal(GamePalette.DefaultPaletteValues[0], gamePalette.GetPaletteIndexValue(0));
    }

    [Fact]
    public void TheArcadeShipsTwelveRampsAndTheirStartMasks()
    {
        // $576D: twelve 4-byte descriptors (address, mask, 0) — `$59B9`'s `CMPA #$0C` retries
        // until the random index is under twelve.
        Assert.Equal(12, TunnelPalette.Ramps.Count);
        Assert.Equal(12, TunnelPalette.StartMasks.Count);

        foreach (var ramp in TunnelPalette.Ramps)
        {
            // A ramp runs to its zero terminator ($59E2 skips a zero and wraps), so a ramp the
            // port stores never CONTAINS one, and the fifteen-value window always fits.
            Assert.True(ramp.Count >= TunnelPalette.PaletteIndexCount, $"ramp of {ramp.Count} is too short");
            Assert.DoesNotContain((byte)0x00, ramp);
        }

        Assert.Equal([0x1F, 0x3F, 0x3F, 0x0F, 0x0F, 0x0F, 0x0F, 0x1F, 0x1F, 0x0F, 0x1F, 0x1F],
            TunnelPalette.StartMasks);
    }

    [Fact]
    public void TheLitPaletteIndicesAreConsecutiveRampValuesSoTheyReadAsAGradient()
    {
        // $59E0: `LDA ,X+ / STA ,Y+` — fifteen CONSECUTIVE ramp values, in palette index order. The walk
        // gives one palette index per ROW, so consecutive rows differ by one value of the ramp: that is
        // the smooth gradient inside each bar, and why a bar is not fifteen stripes.
        var gamePalette = new GamePalette();
        var tunnelPalette = new TunnelPalette(new Random(7));
        tunnelPalette.Start();

        var ramp = TunnelPalette.Ramps[tunnelPalette.RampIndex];
        var index = tunnelPalette.WindowStartIndex;

        tunnelPalette.Apply(gamePalette);

        for (var paletteIndex = 0; paletteIndex < TunnelPalette.PaletteIndexCount; paletteIndex++)
        {
            var expected = ramp[index % ramp.Count];
            index++;

            if (BlackedPaletteIndices(tunnelPalette).Contains(TunnelPalette.FirstPaletteIndex + paletteIndex))
                continue;

            Assert.Equal(expected, gamePalette.GetPaletteIndexValue(TunnelPalette.FirstPaletteIndex + paletteIndex));
        }
    }

    [Fact]
    public void TheWindowAlwaysFitsInsideTheRamp()
    {
        // The window is fifteen values and wraps at the ramp's close ($59E4), so a pass can never
        // read past the table however long the walk runs.
        var tunnelPalette = new TunnelPalette(new Random(5));
        tunnelPalette.Start();

        var ramp = TunnelPalette.Ramps[tunnelPalette.RampIndex];

        for (var pass = 0; pass < 1000; pass++)
        {
            Assert.InRange(tunnelPalette.WindowStartIndex, 0, ramp.Count - 1);
            tunnelPalette.Advance();
        }
    }

    /// <summary>The three palette indices this pass blits black — `$9801+A`, `$9806+A`, `$980B+A`.</summary>
    private static int[] BlackedPaletteIndices(TunnelPalette tunnelPalette)
    {
        return TunnelPalette.BlackPaletteIndices
            .Select(offset => TunnelPalette.FirstPaletteIndex + offset + tunnelPalette.BlackOffset)
            .ToArray();
    }
}
