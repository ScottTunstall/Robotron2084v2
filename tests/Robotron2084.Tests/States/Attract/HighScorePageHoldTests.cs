using Robotron2084.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>
///     RRTABLE's <c>TABLE</c> hold and exit (notes §98.8). The ROM plays the page for its
///     full 600 frames (the port, twice that: 1200) with NO switch check at all
///     (<c>TAB888</c>), and only then leaves —
///     and it leaves when the switches are CLEAR (<c>TAB999</c>'s <c>BEQ</c>), so a held
///     switch DELAYS the exit rather than shortening the page. The switch bits are active
///     high, which the movement table at $3031 proves.
/// </summary>
public sealed class HighScorePageHoldTests
{
    /// <summary>How many port ticks the hold lasts: 1200 fiftieths of a second is 24 seconds, at 60 ticks a second.</summary>
    private const int HoldTicks = 1440;

    [Fact]
    public void AHeldSwitchDelaysTheExit_ForTheRoms255Checks()
    {
        var highScorePageHold = new HighScorePageHold();
        for (var tick = 0; tick < HoldTicks; tick++)
            highScorePageHold.Tick(true);

        var ticks = 0;
        while (!highScorePageHold.Tick(true))
        {
            ticks++;
            Assert.True(ticks < 2000, "a held switch never let the page go");
        }

        // 255 checks of four frames each ≈ 1224 ticks, plus the hold.
        Assert.InRange(ticks, 1200, 1250);
        Assert.Equal(255, highScorePageHold.ChecksWithSwitchDown);
    }

    [Fact]
    public void NothingShortensTheHold_NotEvenASwitchHeldDownThroughIt()
    {
        var highScorePageHold = new HighScorePageHold();

        // The port's 1200 fiftieths of a second = 1440 port ticks.
        for (var tick = 0; tick < HoldTicks - 1; tick++)
        {
            Assert.False(highScorePageHold.Tick(true), $"the page left during the hold (tick {tick})");
            Assert.False(highScorePageHold.HoldIsOver);
        }

        Assert.False(highScorePageHold.Tick(true));
        Assert.True(highScorePageHold.HoldIsOver); // the 1200 frames ran out on this tick
    }

    [Fact]
    public void ReleasingTheSwitchesLeavesAtTheNextCheck()
    {
        var highScorePageHold = new HighScorePageHold();
        for (var tick = 0; tick < HoldTicks; tick++)
            highScorePageHold.Tick(false);

        // Hold a switch through five checks, then let go.
        while (highScorePageHold.ChecksWithSwitchDown < 5)
            Assert.False(highScorePageHold.Tick(true));

        var ticks = 0;
        while (!highScorePageHold.Tick(false))
        {
            ticks++;
            Assert.True(ticks < 8, "the page did not leave after the switches cleared");
        }

        Assert.Equal(5, highScorePageHold.ChecksWithSwitchDown);
    }

    [Fact]
    public void WithNothingHeld_ThePageLeavesOneNapFourAfterTheHold()
    {
        var highScorePageHold = new HighScorePageHold();
        for (var tick = 0; tick < HoldTicks; tick++)
            highScorePageHold.Tick(false);

        // TAB777's NAP 4 — 4 fiftieths of a second ≈ 4.8 ticks — is the first switch read.
        var ticks = 0;
        while (!highScorePageHold.Tick(false))
        {
            ticks++;
            Assert.True(ticks < 8, "the page never left an idle cabinet");
        }

        Assert.InRange(ticks, 3, 5);
        Assert.Equal(0, highScorePageHold.ChecksWithSwitchDown);
    }
}
