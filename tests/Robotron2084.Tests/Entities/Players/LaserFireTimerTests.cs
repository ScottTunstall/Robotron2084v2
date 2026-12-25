using Robotron2084.Core.Models;
using Robotron2084.Entities.Players;
using Xunit;

namespace Robotron2084.Tests.Entities.Players;

/// <summary>
///     When the player's lasers are due, against <c>READ_PLAYER_FIRE_JOYSTICK</c> (<c>$31C1</c>): on the second frame the
///     stick is held one way, and on every eighth.
/// </summary>
public sealed class LaserFireTimerTests
{
    [Fact]
    public void AHeldControl_FiresOnTheSecondArcadeFrameAfterThePress_ThenOnEveryEighth()
    {
        // The press is seen on tick 1, where the first arcade frame ends. The count is 2 two frames later ($31D9), and 8, 16,
        // 24 and 32 after that ($31DD). A frame is 1.2 ticks.
        Assert.Equal([3, 10, 20, 29, 39], GetShotTicks(new LaserFireTimer(), 40, _ => Direction8.Up));
    }

    [Fact]
    public void TurningWhileFiring_FiresTheNewWay_TwoArcadeFramesAfterTheTurnIsSeen()
    {
        // The turn is seen on tick 5, where the fifth frame ends. Two frames later is tick 8, and 6 after that is 15.
        Assert.Equal([3, 8, 15], GetShotTicks(new LaserFireTimer(), 16, tick => tick < 5 ? Direction8.Up : Direction8.Right));
    }

    [Fact]
    public void AShotThatCannotBeFired_IsDueAgainOnTheNextArcadeFrame()
    {
        var timer = new LaserFireTimer();
        Assert.Equal([3], GetShotTicks(timer, 4, _ => Direction8.Up));
        timer.TryAgainOnNextArcadeFrame();

        Assert.True(timer.Tick(Direction8.Up)); // the next frame ends on tick 4
    }

    [Fact]
    public void LettingGoAndPressingAgain_WaitsTwoArcadeFramesAgain()
    {
        // The press is seen again on tick 5, and two frames later is tick 8.
        Assert.Equal([3, 8], GetShotTicks(new LaserFireTimer(), 10, tick => tick == 4 ? null : Direction8.Up));
    }

    private static List<int> GetShotTicks(LaserFireTimer timer, int tickCount, Func<int, Direction8?> getDirection)
    {
        List<int> ticks = [];
        for (var tick = 0; tick < tickCount; tick++)
            if (timer.Tick(getDirection(tick)))
                ticks.Add(tick);

        return ticks;
    }
}
