using Robotron2084.Core.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Tanks;

/// <summary>How many may be on the playfield at once.</summary>
public sealed class TankSpawnerTests
{
    private static readonly IntVector2 Spot = new(300, 200);

    [Fact]
    public void AQuarkMayDropTanksOnlyUpToTheirLimit()
    {
        var tankSpawner = new PlayFieldBuilder().Build().MidWaveSpawners.TankSpawner;

        for (var i = 0; i < SpawnTuning.MaxTanks; i++)
        {
            Assert.True(tankSpawner.CanSpawn());
            tankSpawner.Spawn(Spot);
        }

        Assert.False(tankSpawner.CanSpawn());
    }
}
