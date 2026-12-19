using Robotron2084.Core.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Missiles.CruiseMissiles;

/// <summary>How many may be on the playfield at once.</summary>
public sealed class CruiseMissileSpawnerTests
{
    private static readonly IntVector2 Spot = new(300, 200);

    [Fact]
    public void ABrainMayFireCruiseMissilesOnlyUpToTheirLimit()
    {
        var cruiseMissileSpawner = new PlayFieldBuilder().Build().MidWaveSpawners.CruiseMissileSpawner;

        for (var i = 0; i < CruiseMissileTuning.Max; i++)
        {
            Assert.True(cruiseMissileSpawner.CanSpawn());
            cruiseMissileSpawner.Spawn(Spot);
        }

        Assert.False(cruiseMissileSpawner.CanSpawn());
    }
}
