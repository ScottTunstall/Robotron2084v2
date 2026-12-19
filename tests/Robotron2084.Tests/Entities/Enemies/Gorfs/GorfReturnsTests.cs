using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Gorfs;

/// <summary>The Gorfs that come back to drop the grunts a Gorf that was shot did not drop.</summary>
public sealed class GorfReturnsTests
{
    [Fact]
    public void AGorfComesBackWhenItsWaitIsOver_AndOnlyOnce()
    {
        var playField = new PlayFieldBuilder().Build();
        var gorfReturns = playField.GorfReturns;
        Assert.False(gorfReturns.IsAnyWaiting());

        gorfReturns.Schedule(3, 10);
        for (var tick = 1; tick < GorfTuning.ReturnDelayTicks; tick++)
            gorfReturns.Update();

        Assert.True(gorfReturns.IsAnyWaiting());
        Assert.Empty(playField.PlayfieldEntities.Gorfs);

        gorfReturns.Update();
        Assert.False(gorfReturns.IsAnyWaiting());
        Assert.Single(playField.PlayfieldEntities.Gorfs);

        gorfReturns.Update();
        Assert.Single(playField.PlayfieldEntities.Gorfs);
    }

    [Fact]
    public void AWaveIsNotClearedWhileAGorfIsToComeBack()
    {
        var playField = new PlayFieldBuilder().Build();
        Assert.True(playField.IsWaveCleared());

        playField.GorfReturns.Schedule(1, 10);

        Assert.False(playField.IsWaveCleared());
    }
}
