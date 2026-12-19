using Robotron2084.Core.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield.Spawning;

/// <summary>How many of each thing a robot makes may be on the playfield at once.</summary>
public sealed class MidWaveSpawnerLimitTests
{
    private static readonly IntVector2 Spot = new(300, 200);

    [Fact]
    public void ASpheroidMayDropEnforcersOnlyUpToTheirLimit()
    {
        var midWaveSpawner = new PlayFieldBuilder().Build().MidWaveSpawner;

        AssertLimit(SpawnTuning.MaxEnforcers, midWaveSpawner.CanDropEnforcer, () => midWaveSpawner.SpawnEnforcer(Spot));
    }

    [Fact]
    public void AnEnforcerMayFireSparksOnlyUpToTheirLimit()
    {
        var midWaveSpawner = new PlayFieldBuilder().Build().MidWaveSpawner;

        AssertLimit(SparkTuning.MaxActiveSparks, midWaveSpawner.CanFireSpark, () => midWaveSpawner.SpawnSpark(Spot, Spot));
    }

    [Fact]
    public void AQuarkMayDropTanksOnlyUpToTheirLimit()
    {
        var midWaveSpawner = new PlayFieldBuilder().Build().MidWaveSpawner;

        AssertLimit(SpawnTuning.MaxTanks, midWaveSpawner.CanDropTank, () => midWaveSpawner.SpawnTank(Spot));
    }

    [Fact]
    public void ABrainMayFireCruiseMissilesOnlyUpToTheirLimit()
    {
        var midWaveSpawner = new PlayFieldBuilder().Build().MidWaveSpawner;

        AssertLimit(CruiseMissileTuning.Max, midWaveSpawner.CanFireCruiseMissile, () => midWaveSpawner.SpawnCruiseMissile(Spot));
    }

    private static void AssertLimit(int limit, Func<bool> canSpawn, Action spawn)
    {
        for (var i = 0; i < limit; i++)
        {
            Assert.True(canSpawn());
            spawn();
        }

        Assert.False(canSpawn());
    }
}
