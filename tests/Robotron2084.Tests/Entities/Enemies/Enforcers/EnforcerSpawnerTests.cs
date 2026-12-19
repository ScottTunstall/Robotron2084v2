using Robotron2084.Core.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Enforcers;

/// <summary>How many may be on the playfield at once.</summary>
public sealed class EnforcerSpawnerTests
{
    private static readonly IntVector2 Spot = new(300, 200);

    [Fact]
    public void ASpheroidMayDropEnforcersOnlyUpToTheirLimit()
    {
        var enforcerSpawner = new PlayFieldBuilder().Build().MidWaveSpawners.EnforcerSpawner;

        for (var i = 0; i < SpawnTuning.MaxEnforcers; i++)
        {
            Assert.True(enforcerSpawner.CanSpawn());
            enforcerSpawner.Spawn(Spot);
        }

        Assert.False(enforcerSpawner.CanSpawn());
    }
}
