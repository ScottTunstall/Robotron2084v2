using Microsoft.Xna.Framework;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Playfield;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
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
                typeof(Tank), typeof(Brain), typeof(Prog), typeof(EvilOtto), typeof(FamilyMember)
            },
            kinds);
    }

    [Fact]
    public void ARunnerDoesNotMoveUntilItIsToldToRunOff()
    {
        var playField = CreateFieldWithEveryRunner();

        foreach (var runner in playField.PlayfieldEntities.GetAliveRunners())
        {
            var before = runner.GetBounds();
            runner.UpdateRunningOff();
            Assert.Equal(before, runner.GetBounds());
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
            var before = runner.GetBounds();
            runner.UpdateRunningOff();
            runner.UpdateRunningOff();
            before.Offset(step.X * 2, step.Y * 2);
            Assert.Equal(before, runner.GetBounds());
        }
    }

    [Fact]
    public void FacingAWayMovesNoRunner()
    {
        var playField = CreateFieldWithEveryRunner();

        foreach (var runner in playField.PlayfieldEntities.GetAliveRunners())
        {
            var before = runner.GetBounds();
            runner.Face(Direction8.DownLeft);
            runner.UpdateRunningOff();
            Assert.Equal(before, runner.GetBounds());
        }
    }

    [Theory]
    [InlineData(Direction8.UpLeft, Direction8.Left)]
    [InlineData(Direction8.Right, Direction8.Right)]
    [InlineData(Direction8.DownRight, Direction8.Right)]
    [InlineData(Direction8.Up, Direction8.Up)]
    public void AHulkFacesTheWay_SideOnForASlant(Direction8 way, Direction8 expected)
    {
        var hulk = CreateFieldWithEveryRunner().PlayfieldEntities.Hulks[0];

        hulk.Face(way);

        Assert.Equal(expected, hulk.Direction);
        Assert.Equal(Hulk.GetFrames(expected)[0], hulk.AnimationFrameIndex);
    }

    [Theory]
    [InlineData(Direction8.Left)]
    [InlineData(Direction8.Up)]
    [InlineData(Direction8.DownRight)]
    public void AFamilyMemberFacesTheWay(Direction8 way)
    {
        var familyMember = CreateFieldWithEveryRunner().PlayfieldEntities.FamilyList[0];

        familyMember.Face(way);

        Assert.Equal(FamilyMember.GetWalkAnimationFrameIndex(FamilyMember.GetDirectionBlock(way), 0), familyMember.AnimationFrameIndex);
    }

    [Theory]
    [InlineData(Direction8.Left, WalkSequence.Left)]
    [InlineData(Direction8.DownRight, WalkSequence.Right)]
    [InlineData(Direction8.Up, WalkSequence.Up)]
    public void ABrainAndAProgFaceTheWay(Direction8 way, WalkSequence expected)
    {
        var playField = CreateFieldWithEveryRunner();
        var brain = playField.PlayfieldEntities.Brains[0];
        var prog = playField.PlayfieldEntities.Progs[0];

        brain.Face(way);
        prog.Face(way);

        Assert.Equal(Brain.GetWalkAnimationFrameIndex(expected, 0), brain.GetWalkAnimationFrameIndex());
        Assert.Equal(Prog.GetWalkAnimationFrameIndex(expected, 0), prog.GetWalkAnimationFrameIndex());
    }

    [Theory]
    [InlineData(Direction8.Left)]
    [InlineData(Direction8.Down)]
    public void ABerzerkRobotFacesTheWay(Direction8 way)
    {
        var berzerkRobot = CreateFieldWithEveryRunner().PlayfieldEntities.BerzerkRobots[0];

        berzerkRobot.Face(way);

        Assert.Equal(BerzerkRobot.GetWalkSequenceTowards(IntVector2.Zero, way.ToIntVector()), berzerkRobot.WalkSequence);
    }

    [Fact]
    public void TheRunOffStepIsTenTimesThePlayersSpeedEachWay_ToTheNearestPixel()
    {
        var step = new RunOffMotion(Direction8.DownLeft).Step;

        // 1200 port pixels a second is 20 a tick.
        Assert.Equal(new IntVector2(-20, 20), step);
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
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(new IntVector2(300, 200));
        playField.PlayfieldEntities.Progs.Add(new Prog(playField.EntityParams, new IntVector2(320, 220), FamilyMemberKind.Mikey));
        playField.PlayfieldEntities.EvilOttos.Add(new EvilOtto(playField.EntityParams, new IntVector2(120, 120), playField.Player));
        playField.Update(new GameTime());
        return playField;
    }
}
