using Microsoft.Xna.Framework;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>
///     The playfield lets the robots a wave holds back in through the doors in its walls, when the enemies left are few
///     (port only; notes §157).
/// </summary>
public sealed class PlayFieldDoorwayTests
{
    private const int TicksLimit = 20_000;

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact]
    public void AFieldLetsInEveryRobotItHoldsBack_AndIsNotWonUntilAllHaveComeAndTheDoorsHaveShut()
    {
        var waveParams = new WaveParams(2, GruntCount: 15, Openings: 1, GruntReserveCount: 15);
        var playField = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(5).Build();
        var gruntsKilled = 0;

        for (var tick = 0; tick < TicksLimit && !playField.IsWaveCleared(); tick++)
        {
            playField.Update(OneTick);
            foreach (var grunt in playField.FieldEntities.Grunts.GetAlive())
            {
                grunt.Kill();
                gruntsKilled++;
            }
        }

        Assert.True(playField.IsWaveCleared());
        Assert.Equal(30, gruntsKilled);
    }

    [Fact]
    public void NoRobotComesIn_WhileMoreEnemiesAreLeftThanTheMost_ButTheyComeOnceTheEnemiesAreFew()
    {
        const int gruntCount = DoorwayTuning.MostEnemiesLeftForRelease + 1;
        var waveParams = new WaveParams(2, GruntCount: gruntCount, Openings: 4, GruntReserveCount: gruntCount);
        var playField = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(7).Build();

        for (var tick = 0; tick < 2_000; tick++)
            playField.Update(OneTick);

        Assert.Equal(gruntCount, playField.FieldEntities.Grunts.CountAlive());
        Assert.Equal(gruntCount, playField.GetWaveParamsForNextLife().GruntReserveCount);

        foreach (var grunt in playField.FieldEntities.Grunts.GetAlive().Skip(DoorwayTuning.FewestEnemiesLeftForRelease))
            grunt.Kill();

        for (var tick = 0; tick < 2_000; tick++)
            playField.Update(OneTick);

        Assert.Equal(DoorwayTuning.FewestEnemiesLeftForRelease + gruntCount, playField.FieldEntities.Grunts.CountAlive());
        Assert.Equal(0, playField.GetWaveParamsForNextLife().GruntReserveCount);
    }

    [Fact]
    public void AFieldWithNoReserve_HoldsNothingBack()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(2, GruntCount: 3, Openings: 1)).WithSeed(3).Build();
        var gruntsKilled = 0;

        for (var tick = 0; tick < TicksLimit && !playField.IsWaveCleared(); tick++)
        {
            playField.Update(OneTick);
            foreach (var grunt in playField.FieldEntities.Grunts.GetAlive())
            {
                grunt.Kill();
                gruntsKilled++;
            }
        }

        Assert.True(playField.IsWaveCleared());
        Assert.Equal(3, gruntsKilled);
    }

    [Fact]
    public void TheNextLifeKeepsItsDoorsAndEveryRobotStillHeldBack()
    {
        var waveParams = new WaveParams(2, GruntCount: 20, Openings: 4, GruntReserveCount: 7, BrainReserveCount: 2, SpheroidReserveCount: 3,
            QuarkReserveCount: 1, TankReserveCount: 4, BerzerkRobotReserveCount: 5);
        var playField = new PlayFieldBuilder().WithParameters(waveParams).Build();

        var next = playField.GetWaveParamsForNextLife();

        Assert.Equal(4, next.Openings);
        Assert.Equal([7, 2, 3, 1, 4, 5],
            [next.GruntReserveCount, next.BrainReserveCount, next.SpheroidReserveCount, next.QuarkReserveCount, next.TankReserveCount, next.BerzerkRobotReserveCount]);
    }
}
