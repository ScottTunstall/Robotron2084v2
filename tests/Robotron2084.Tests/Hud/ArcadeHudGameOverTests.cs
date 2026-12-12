using Robotron2084.Core;
using Robotron2084.Hud;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Hud;

/// <summary>
///     A player out of a simultaneous game (port only): a white "GAME OVER" takes turns with their score where the score
///     is drawn, three seconds each, starting with "GAME OVER".
/// </summary>
public sealed class ArcadeHudGameOverTests
{
    private const int TicksEach = HudLayout.HudGameOverAlternateSeconds * ArcadeClock.PortTicksPerSecond;

    [Fact]
    public void TheTurnsAreThreeSecondsEach()
    {
        Assert.Equal(3 * ArcadeClock.PortTicksPerSecond, TicksEach);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(TicksEach - 1, true)]
    [InlineData(TicksEach, false)]
    [InlineData(TicksEach * 2 - 1, false)]
    [InlineData(TicksEach * 2, true)]
    [InlineData(TicksEach * 3, false)]
    public void GameOverAndTheScoreTakeTurns_StartingWithGameOver(int ticksSinceOut, bool isGameOverShown)
    {
        Assert.Equal(isGameOverShown, ArcadeHud.IsGameOverShownInScore(ticksSinceOut));
    }
}
