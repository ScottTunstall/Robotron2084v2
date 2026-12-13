using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>
///     Every robot and family member can run off the screen when the last life of a one-player EXTENDED game is lost
///     (<see cref="IRunsOff" />): told the way, each takes the same quick step on every tick.
/// </summary>
public sealed class RunOffTests
{
    [Fact]
    public void EveryKindOfRunnerOnTheFieldCanRunOff()
    {
        var playField = CreateFieldWithEveryRunner();

        var kinds = playField.PlayfieldEntities.GetAliveRunners().Select(runner => runner.GetType()).ToHashSet();

        Assert.Equal(
            new HashSet<Type>
            {
                typeof(Grunt), typeof(BerzerkRobot), typeof(Hulk), typeof(Spheroid), typeof(Enforcer), typeof(Quark),
                typeof(Tank), typeof(Brain), typeof(Prog), typeof(FamilyMember)
            },
            kinds);
    }

    [Fact]
    public void ARunnerDoesNotMoveUntilItIsToldToRunOff()
    {
        var playField = CreateFieldWithEveryRunner();

        foreach (var runner in playField.PlayfieldEntities.GetAliveRunners())
        {
            var before = runner.Position;
            runner.UpdateRunningOff();
            Assert.Equal(before, runner.Position);
        }
    }

    [Theory]
    [InlineData(Direction8.Up)]
    [InlineData(Direction8.DownRight)]
    [InlineData(Direction8.Left)]
    [InlineData(Direction8.UpLeft)]
    public void EveryRunnerTakesTheRunOffStepTheWayItIsTold(Direction8 way)
    {
        var playField = CreateFieldWithEveryRunner();
        var step = new RunOffMotion(way).Step;

        foreach (var runner in playField.PlayfieldEntities.GetAliveRunners())
        {
            runner.RunOff(way);
            var before = runner.Position;
            runner.UpdateRunningOff();
            runner.UpdateRunningOff();
            Assert.Equal(before + step + step, runner.Position);
        }
    }

    [Fact]
    public void TheRunOffStepIsThreeTimesThePlayersSpeedEachWay()
    {
        var step = new RunOffMotion(Direction8.DownLeft).Step;

        Assert.Equal(new IntVector2(-PlayerTuning.PlayerSpeedX * 3, PlayerTuning.PlayerSpeedY * 3), step);
    }

    [Fact]
    public void ARunnersWalkMovesOnEveryFewTicks()
    {
        var motion = new RunOffMotion(Direction8.Right);
        var due = Enumerable.Range(0, LastLifeLostTuning.RunOffAnimationIntervalTicks * 3).Select(_ => motion.IsNextFrameDue()).ToList();

        Assert.Equal(3, due.Count(isDue => isDue));
        Assert.True(due[LastLifeLostTuning.RunOffAnimationIntervalTicks - 1]);
    }

    /// <summary>Makes a field with one of every robot and family member that runs off, past the wave start.</summary>
    internal static PlayField CreateFieldWithEveryRunner()
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(1, GruntCount: 1, ElectrodeCount: 2, MommyCount: 1, DaddyCount: 1, MikeyCount: 1,
                HulkCount: 1, BrainCount: 1, SpheroidCount: 1, QuarkCount: 1, TankCount: 1, BerzerkRobotCount: 1))
            .Build();
        playField.SkipWaveStart();
        playField.SpawnEnforcer(new IntVector2(300, 200));
        playField.SpawnProg(new IntVector2(320, 220), FamilyMemberKind.Mikey);
        playField.Update(new GameTime());
        return playField;
    }
}
