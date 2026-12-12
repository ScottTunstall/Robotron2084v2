using Robotron2084.Palette;
using Xunit;

namespace Robotron2084.Tests.Palette;

/// <summary>
///     The high score page's own colour processes — RRTABLE's <c>MAKP LOOPP</c> /
///     <c>MAKP DECAZ</c> / <c>MAKP COLA</c> / <c>MAKP COLC</c> / <c>MAKP COLD</c>
///     (notes §98.5). They are why the arcade's page is never still: the frame's palette index
///     (8) walks COLTAB, which drags the headers' palette index (7) along behind it, and the two
///     lists and their highlights ramp between dark and white on their own phases.
/// </summary>
public sealed class HighScorePaletteTests
{
    [Fact]
    public void Start_BlacksThePaletteAndStartsOnlyTheWallsCycle()
    {
        var (gamePalette, _) = FrameOnly();

        // FRAMER zeroes PCRAM..PCRAM+15 before anything is drawn (the page comes up
        // from black)...
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(0));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(11));

        // ...then MAKP LOOPP's first store shifts palette index 8's old — zero — value into palette index 7.
        Assert.Equal(HighScorePalette.CycleTable[0], gamePalette.GetPaletteIndexValue(8));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(7));

        // The four ramps are NOT running yet: the ROM starts them after the page has
        // printed (MAKP DECAZ/COLA/COLC/COLD follow WRD7V), so the printed rows sit in
        // black palette indices until then.
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(9));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(10));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(12));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(13));
    }

    [Fact]
    public void Start_TakesPaletteIndicesTenTwelveAndThirteenOffTheInGameAnimator()
    {
        var (gamePalette, _) = Started();

        // The ROM kills the game's colour processes when the game ends; in the port the
        // in-game animator owns 10-15 until this suspends the three the page drives.
        foreach (var paletteIndex in HighScorePalette.OwnedPaletteIndices)
            Assert.True(gamePalette.IsPaletteIndexSuspended(paletteIndex), $"palette index {paletteIndex}");

        Assert.False(gamePalette.IsPaletteIndexSuspended(8));
        Assert.False(gamePalette.IsPaletteIndexSuspended(11));
        Assert.False(gamePalette.IsPaletteIndexSuspended(14));
    }

    [Fact]
    public void StartRamps_BringsTheFourRampsUpInTheirOwnPhases()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        cycleHighScorePalette.StartRamps(gamePalette);

        Assert.True(cycleHighScorePalette.RampsStarted);
        Assert.Equal(HighScorePalette.RampTable[7], gamePalette.GetPaletteIndexValue(9)); // DECAZ starts at CATAB+7
        Assert.Equal(HighScorePalette.RampTable[0], gamePalette.GetPaletteIndexValue(10)); // COLA starts at CATAB
        Assert.Equal(HighScorePalette.AccentTable[7], gamePalette.GetPaletteIndexValue(12)); // COLC starts at CCTAB+7
        Assert.Equal(HighScorePalette.AccentTable[0], gamePalette.GetPaletteIndexValue(13)); // COLD starts at CCTAB

        // Starting them twice is a no-op (the ROM's MAKPs happen once).
        for (var tick = 0; tick < 5; tick++)
            cycleHighScorePalette.Update(gamePalette);

        var stepped = (byte)gamePalette.GetPaletteIndexValue(9);
        cycleHighScorePalette.StartRamps(gamePalette);
        Assert.Equal(stepped, gamePalette.GetPaletteIndexValue(9));
    }

    [Fact]
    public void Stop_GivesTheDefaultPaletteAndTheCyclingPaletteIndicesBack()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        for (var tick = 0; tick < 40; tick++)
            cycleHighScorePalette.Update(gamePalette);

        cycleHighScorePalette.Stop(gamePalette);

        for (var paletteIndex = 0; paletteIndex <= 15; paletteIndex++)
        {
            Assert.Equal(GamePalette.DefaultPaletteValues[paletteIndex], gamePalette.GetPaletteIndexValue(paletteIndex));
            Assert.False(gamePalette.IsPaletteIndexSuspended(paletteIndex), $"palette index {paletteIndex}");
        }
    }

    [Fact]
    public void TheHighlightRamps_MatchTheirOwnTableAndPhase()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        for (var tick = 0; tick < 5; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(0xD2, gamePalette.GetPaletteIndexValue(12)); // COLC was started at CCTAB+7 ($E4)
        Assert.Equal(0xFF, gamePalette.GetPaletteIndexValue(13)); // COLD is still in CCTAB's seven $FFs
    }

    [Fact]
    public void TheListRamps_StepEveryFourArcadeFramesAndWrapAtTheTablesTerminator()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        Assert.Equal(0x07, gamePalette.GetPaletteIndexValue(9));
        Assert.Equal(0x07, gamePalette.GetPaletteIndexValue(10));

        // 4 fiftieths of a second = 24 clock units = 4.8 ticks: the first step lands on tick 5.
        for (var tick = 0; tick < 5; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(0x57, gamePalette.GetPaletteIndexValue(9)); // CATAB+8 — DECAZ is a step ahead
        Assert.Equal(0x07, gamePalette.GetPaletteIndexValue(10)); // COLA's table opens with eight $07s

        // DECAZ's walk on from there: $A7 $FF $A7 $57 then the $00 terminator sends it
        // back to the START of CATAB, so its eight $07s come round again — the ramp never
        // lands on black.
        var changes = new List<byte>();
        var last = (byte)gamePalette.GetPaletteIndexValue(9);
        for (var tick = 0; tick < 400; tick++)
        {
            cycleHighScorePalette.Update(gamePalette);
            var now = (byte)gamePalette.GetPaletteIndexValue(9);
            if (now != last)
            {
                changes.Add(now);
                last = now;
            }
        }

        Assert.Equal(
            new byte[] { 0xA7, 0xFF, 0xA7, 0x57, 0x07, 0x57, 0xA7, 0xFF, 0xA7, 0x57, 0x07, 0x57 },
            changes.Take(12));
    }

    [Fact]
    public void TheRampsDoNotRunBeforeTheyAreStarted()
    {
        var (gamePalette, cycleHighScorePalette) = FrameOnly();

        for (var tick = 0; tick < 100; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(9));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(10));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(12));
        Assert.Equal(0x00, gamePalette.GetPaletteIndexValue(13));

        // ...the wall's cycle runs regardless (it comes up with the frame).
        Assert.NotEqual(0x00, gamePalette.GetPaletteIndexValue(8));
    }

    [Fact]
    public void TheWallCycle_RunsTheWholeTableAndStartsItAgain()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        // 21 entries at 3 fiftieths of a second each = 63 fiftieths of a second = 378 clock units = 75.6 port ticks,
        // so one lap later the process is back at the table's start.
        for (var tick = 0; tick < 76; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(HighScorePalette.CycleTable[0], gamePalette.GetPaletteIndexValue(8));
    }

    [Fact]
    public void TheWallCycle_StepsEveryThreeArcadeFramesAndWalksTheOldColourDownAPaletteIndex()
    {
        var (gamePalette, cycleHighScorePalette) = Started();

        // 3 fiftieths of a second = 18 clock units = 3.6 port ticks, so the first step lands on tick 4.
        for (var tick = 0; tick < 3; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(HighScorePalette.CycleTable[0], gamePalette.GetPaletteIndexValue(8));

        cycleHighScorePalette.Update(gamePalette);
        Assert.Equal(HighScorePalette.CycleTable[1], gamePalette.GetPaletteIndexValue(8));
        Assert.Equal(HighScorePalette.CycleTable[0], gamePalette.GetPaletteIndexValue(7));

        for (var tick = 0; tick < 4; tick++)
            cycleHighScorePalette.Update(gamePalette);

        Assert.Equal(HighScorePalette.CycleTable[2], gamePalette.GetPaletteIndexValue(8));
        Assert.Equal(HighScorePalette.CycleTable[1], gamePalette.GetPaletteIndexValue(7));
        Assert.Equal(HighScorePalette.CycleTable[0], gamePalette.GetPaletteIndexValue(6));
    }

    /// <summary>Started but with the four ramps still to come (the ROM's page order).</summary>
    private static (GamePalette GamePalette, HighScorePalette HighScorePalette) FrameOnly()
    {
        var gamePalette = new GamePalette();
        var cycleHighScorePalette = new HighScorePalette();
        cycleHighScorePalette.Start(gamePalette);
        return (gamePalette, cycleHighScorePalette);
    }

    private static (GamePalette GamePalette, HighScorePalette HighScorePalette) Started()
    {
        var gamePalette = new GamePalette();
        var cycleHighScorePalette = new HighScorePalette();
        cycleHighScorePalette.Start(gamePalette);
        cycleHighScorePalette.StartRamps(gamePalette);
        return (gamePalette, cycleHighScorePalette);
    }
}
