using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>How many shells the tanks may fire in a wave.</summary>
public sealed class TankShellLimitTests
{
    [Fact]
    public void WithTheBug_TheWavesCountRunsOut_AndALaserKillGivesOneBack()
    {
        var tankShellLimit = new TankShellLimit([], true);
        FireUntilTheCountRunsOut(tankShellLimit);

        Assert.False(tankShellLimit.CanFireShell());

        tankShellLimit.CountShellDestroyed();
        Assert.True(tankShellLimit.CanFireShell());
    }

    [Fact]
    public void WithoutTheBug_TheWavesCountDoesNotMatter()
    {
        var tankShellLimit = new TankShellLimit([], false);
        FireUntilTheCountRunsOut(tankShellLimit);

        Assert.True(tankShellLimit.CanFireShell());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFullScreenOfShells_StopsTheTanks(bool tankShellBugEnabled)
    {
        TankShellList tankShells = [];
        var tankShellLimit = new TankShellLimit(tankShells, tankShellBugEnabled);
        for (var i = 0; i < TankShellTuning.MaxActiveShells; i++)
        {
            Assert.True(tankShellLimit.CanFireShell());
            tankShells.Add(new TankShell(TestEntityParams.Create(new Random(i)), new IntVector2(300, 200),
                new TankShellAimParams(new IntVector2(400, 300), 1, PlayFieldBuilder.DefaultBounds)));
        }

        Assert.False(tankShellLimit.CanFireShell());
    }

    private static void FireUntilTheCountRunsOut(TankShellLimit tankShellLimit)
    {
        for (var i = 0; i <= SpawnTuning.MaxShellCount; i++)
        {
            Assert.True(tankShellLimit.CanFireShell());
            tankShellLimit.CountShellFired();
        }
    }
}
