using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>What an EXTENDED wave table can be asked about its waves (port only).</summary>
public sealed class ExtendedWavesTests
{
    private static readonly ExtendedWaveTableRow WaveWithoutDoors = ExtendedWaveTableDefaults.Table.Waves[0] with
    {
        GruntReserveCount = 0, SpheroidReserveCount = 0, QuarkReserveCount = 0, BerzerkRobotReserveCount = 0, Openings = 0
    };

    [Fact]
    public void GetFirstWaveWithDoors_IsTheFirstWaveThatHoldsRobotsBack()
    {
        var extendedWaves = new ExtendedWaves(
        [
            WaveWithoutDoors with { WaveNumber = 1 },
            WaveWithoutDoors with { WaveNumber = 2 },
            WaveWithoutDoors with { WaveNumber = 3, GruntReserveCount = 5, Openings = 1 },
            WaveWithoutDoors with { WaveNumber = 4, GruntReserveCount = 5, Openings = 1 }
        ], 1);

        Assert.Equal(3, extendedWaves.GetFirstWaveWithDoors());
    }

    [Fact]
    public void GetFirstWaveWithDoors_WithNoDoorsInTheTable_IsNull()
    {
        var extendedWaves = new ExtendedWaves([WaveWithoutDoors with { WaveNumber = 1 }], 1);

        Assert.Null(extendedWaves.GetFirstWaveWithDoors());
    }
}
