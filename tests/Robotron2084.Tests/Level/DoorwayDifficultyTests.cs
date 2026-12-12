using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>
///     The difficulty setting multiplies the robots a wave holds back for its doors, and moves how many come through a door
///     at a time, within limits (port only; notes §157).
/// </summary>
public sealed class DoorwayDifficultyTests
{
    private static readonly WaveParams TableWave = new(2, GruntCount: 15, GruntMoveDelay: 12, Openings: 1, GruntReserveCount: 15,
        BrainReserveCount: 4, SpheroidReserveCount: 3, QuarkReserveCount: 2, TankReserveCount: 1, BerzerkRobotReserveCount: 5);

    [Fact]
    public void TheRecommendedSetting_KeepsTheTablesReserve_AndItsRobotsPerDoor()
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(TableWave, GameSettings.RecommendedDifficulty);

        Assert.Equal(TableWave with { RobotsPerDoor = DoorwayTuning.RobotsPerDoor }, waveParams);
    }

    [Fact]
    public void TheHardestSetting_DoublesTheReserve()
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(TableWave, GameSettings.MaxDifficulty);

        Assert.Equal([30, 8, 6, 4, 2, 10], GetReserves(waveParams));
    }

    [Fact]
    public void TheLowestSetting_HoldsNothingBack()
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(TableWave, GameSettings.MinimumDifficulty);

        Assert.Equal([0, 0, 0, 0, 0, 0], GetReserves(waveParams));
    }

    [Theory]
    [InlineData(4, 12, 3, 9)]
    [InlineData(6, 18, 4, 14)]
    [InlineData(7, 21, 5, 16)]
    public void TheReserveIsMultipliedByTheSettingOverTheRecommendedOne(int difficulty, int grunts, int brains, int robotsPerDoor)
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(TableWave, difficulty);

        Assert.Equal(grunts, waveParams.GruntReserveCount);
        Assert.Equal(brains, waveParams.BrainReserveCount);
        Assert.Equal(robotsPerDoor, waveParams.RobotsPerDoor);
    }

    [Fact]
    public void TheRobotsPerDoor_RiseWithTheSetting_ButStayWithinTheirLimits()
    {
        var previous = 0;
        for (var difficulty = GameSettings.MinimumDifficulty; difficulty <= GameSettings.MaxDifficulty; difficulty++)
        {
            var robotsPerDoor = DoorwayDifficulty.GetRobotsPerDoor(difficulty);

            Assert.InRange(robotsPerDoor, DoorwayTuning.FewestRobotsPerDoor, DoorwayTuning.MostRobotsPerDoor);
            Assert.True(robotsPerDoor >= previous, $"setting {difficulty} lets fewer through a door than the one below it");
            previous = robotsPerDoor;
        }

        Assert.Equal(DoorwayTuning.MostRobotsPerDoor, DoorwayDifficulty.GetRobotsPerDoor(GameSettings.MaxDifficulty));
    }

    [Fact]
    public void NothingButTheReserveAndTheRobotsPerDoorChanges()
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(TableWave, GameSettings.MaxDifficulty);

        Assert.Equal(TableWave with { RobotsPerDoor = waveParams.RobotsPerDoor, GruntReserveCount = 30, BrainReserveCount = 8,
            SpheroidReserveCount = 6, QuarkReserveCount = 4, TankReserveCount = 2, BerzerkRobotReserveCount = 10 }, waveParams);
    }

    [Fact]
    public void AWaveThatHoldsNothingBack_StillHoldsNothingBack_AtTheHardestSetting()
    {
        var waveParams = DoorwayDifficulty.GetWaveParams(new WaveParams(2, GruntCount: 15), GameSettings.MaxDifficulty);

        Assert.Equal([0, 0, 0, 0, 0, 0], GetReserves(waveParams));
    }

    private static int[] GetReserves(WaveParams waveParams)
    {
        return
        [
            waveParams.GruntReserveCount, waveParams.BrainReserveCount, waveParams.SpheroidReserveCount, waveParams.QuarkReserveCount,
            waveParams.TankReserveCount, waveParams.BerzerkRobotReserveCount
        ];
    }
}
