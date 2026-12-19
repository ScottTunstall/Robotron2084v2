using Robotron2084.Core.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Missiles.Sparks;

/// <summary>How many may be on the playfield at once.</summary>
public sealed class SparkSpawnerTests
{
    private static readonly IntVector2 Spot = new(300, 200);

    [Fact]
    public void AnEnforcerMayFireSparksOnlyUpToTheirLimit()
    {
        var sparkSpawner = new PlayFieldBuilder().Build().MidWaveSpawners.SparkSpawner;

        for (var i = 0; i < SparkTuning.MaxActiveSparks; i++)
        {
            Assert.True(sparkSpawner.CanSpawn());
            sparkSpawner.Spawn(Spot, Spot);
        }

        Assert.False(sparkSpawner.CanSpawn());
    }
}
