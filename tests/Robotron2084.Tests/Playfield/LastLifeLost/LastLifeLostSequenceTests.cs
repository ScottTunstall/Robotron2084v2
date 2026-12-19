using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield.LastLifeLost;
using Robotron2084.Playfield.LastLifeLost.Models;
using Robotron2084.Tests.Entities;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield.LastLifeLost;

/// <summary>
///     The end of a one-player EXTENDED game whose last life is lost: the dead player lies there, the robots and the
///     family run off, the wall goes, and a stretcher walks on, picks the dead player up and carries them off.
/// </summary>
public sealed class LastLifeLostSequenceTests
{
    /// <summary>More ticks than any step of the sequence takes.</summary>
    private const int TicksEnough = 2000;

    [Fact]
    public void TheShotsAndTheLasersGoAndThePlayerIsTakenOffTheField()
    {
        var playField = RunOffTests.CreateFieldWithEveryRunner();
        playField.MidWaveSpawners.SparkSpawner.Spawn(new IntVector2(300, 200), playField.Player.Position);
        Assert.True(playField.PlayfieldPlayers.TryFireLaser(playField.Player, playField.Player.Position, Direction8.Right));

        _ = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);

        Assert.Empty(playField.PlayfieldEntities.Sparks);
        Assert.Empty(playField.PlayfieldPlayers.GetActiveLasers());
        Assert.True(playField.Player.IsDead());
    }

    [Fact]
    public void TheDeadPlayerLiesInTheMiddleOfWhereThePlayerStoodWithTheirFeetOnTheSameGround()
    {
        var playField = new PlayFieldBuilder().Build();
        var playerBounds = playField.Player.GetBounds();

        var sequence = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);
        var deadBounds = sequence.DeadPlayer.GetBounds();

        Assert.Equal(playerBounds.Bottom, deadBounds.Bottom);
        Assert.Equal(playerBounds.Center.X, deadBounds.Center.X);
    }

    [Fact]
    public void TheRunnersStandStillForTwoSecondsBeforeTheyAreSentOff()
    {
        var playField = RunOffTests.CreateFieldWithEveryRunner();
        var sequence = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);
        var positions = playField.PlayfieldEntities.GetAliveRunners().Select(runner => runner.Position).ToList();

        for (var tick = 1; tick < LastLifeLostTuning.WaitBeforeRunningOffTicks; tick++)
            sequence.Update(new GameTime());

        Assert.Equal(LastLifeLostPhase.LyingStill, sequence.Phase);
        Assert.Equal(positions, playField.PlayfieldEntities.GetAliveRunners().Select(runner => runner.Position));

        sequence.Update(new GameTime());

        Assert.Equal(2 * ArcadeClock.PortTicksPerSecond, LastLifeLostTuning.WaitBeforeRunningOffTicks);
        Assert.Equal(LastLifeLostPhase.RunningOff, sequence.Phase);
    }

    [Fact]
    public void TheRunnersTurnToLookAtTheDeadPlayerAtOnce()
    {
        var playField = RunOffTests.CreateFieldWithEveryRunner();
        var hulk = playField.PlayfieldEntities.Hulks[0];
        var familyMember = playField.PlayfieldEntities.FamilyList[0];

        var sequence = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);
        var body = sequence.DeadPlayer.GetBounds().Center;

        var hulkWay = LookWay.Get(hulk.GetBounds().Center, body);
        var familyWay = LookWay.Get(familyMember.GetBounds().Center, body);
        Assert.Equal(Hulk.GetFrames(hulk.Direction)[0], hulk.AnimationFrameIndex);
        Assert.Equal(Math.Sign(hulkWay.ToIntVector().X), Math.Sign(hulk.Direction.ToIntVector().X));
        Assert.Equal(FamilyMember.GetWalkAnimationFrameIndex(FamilyMember.GetDirectionBlock(familyWay), 0), familyMember.AnimationFrameIndex);
    }

    [Fact]
    public void TheStretcherDoesNotComeUntilEveryRunnerIsOffTheScreen()
    {
        var playField = RunOffTests.CreateFieldWithEveryRunner();
        var sequence = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);

        RunUntil(sequence, LastLifeLostPhase.RunningOff);
        while (sequence.Phase == LastLifeLostPhase.RunningOff)
        {
            Assert.Null(sequence.Stretcher);
            Assert.NotEmpty(playField.PlayfieldEntities.Electrodes);
            sequence.Update(new GameTime());
        }

        Assert.True(new Runners(playField).AreOffScreen());
        Assert.Equal(LastLifeLostPhase.StretcherComing, sequence.Phase);
        Assert.NotNull(sequence.Stretcher);
    }

    [Fact]
    public void TheElectrodesGoWithTheWall()
    {
        var playField = RunOffTests.CreateFieldWithEveryRunner();
        var sequence = new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);

        RunUntil(sequence, LastLifeLostPhase.StretcherComing);

        Assert.Empty(playField.PlayfieldEntities.Electrodes);
    }

    [Fact]
    public void TheEmptyStretcherComesOnFromTheLeftWithTheCarriersFeetOnTheDeadPlayersGround()
    {
        var sequence = CreateSequenceOnAnEmptyField();

        RunUntil(sequence, LastLifeLostPhase.StretcherComing);
        var stretcher = sequence.Stretcher!;

        Assert.False(stretcher.IsCarrying);
        Assert.Equal(0, stretcher.GetBounds().Right);
        Assert.Equal(sequence.DeadPlayer.GetBounds().Bottom,
            stretcher.Position.Y + ScreenSize.ToPortPixelsFromArcadePixels(Stretcher.FeetBottomArcadePixels));
    }

    [Fact]
    public void TheStretcherWalksRightUntilItReachesTheDeadPlayerThenPicksThemUp()
    {
        var sequence = CreateSequenceOnAnEmptyField();
        RunUntil(sequence, LastLifeLostPhase.StretcherComing);
        var stretcher = sequence.Stretcher!;

        var previousX = stretcher.Position.X;
        while (sequence.Phase == LastLifeLostPhase.StretcherComing)
        {
            Assert.True(sequence.DeadPlayer.IsLyingThere);
            sequence.Update(new GameTime());
            Assert.True(stretcher.Position.X > previousX);
            previousX = stretcher.Position.X;
        }

        Assert.Equal(LastLifeLostPhase.StretcherGoing, sequence.Phase);
        Assert.Equal(Stretcher.GetPickUpX(sequence.DeadPlayer), stretcher.Position.X);
        Assert.True(stretcher.IsCarrying);
        Assert.False(sequence.DeadPlayer.IsLyingThere);
    }

    [Fact]
    public void TheStretcherWalksAtThreeQuartersOfThePlayersSpeed_ByWholePixelsEachTick()
    {
        var stretcher = new Stretcher(TestTextures.SharedTextureSet, 1, 200);
        var startX = stretcher.Position.X;
        List<int> steps = [];

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
        {
            var before = stretcher.Position.X;
            stretcher.Update();
            steps.Add(stretcher.Position.X - before);
        }

        Assert.Equal(PlayerTuning.PlayerSpeedX * ArcadeClock.PortTicksPerSecond * 3 / 4, stretcher.Position.X - startX);
        Assert.All(steps, step => Assert.InRange(step, 1, PlayerTuning.PlayerSpeedX));
    }

    [Fact]
    public void TheSequenceIsOverOnceTheStretcherHasCarriedTheDeadPlayerOffTheRight()
    {
        var sequence = CreateSequenceOnAnEmptyField();

        RunUntil(sequence, LastLifeLostPhase.Over);

        Assert.True(sequence.IsOver);
        Assert.True(sequence.Stretcher!.Position.X >= ScreenSize.Width);
    }

    /// <summary>Starts the sequence on a field with nothing on it, so the stretcher comes as soon as the dead player has lain still.</summary>
    private static LastLifeLostSequence CreateSequenceOnAnEmptyField()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        return new LastLifeLostSequence(playField, TestTextures.SharedTextureSet);
    }

    /// <summary>Runs the sequence until it reaches a step, failing if it takes far too long.</summary>
    private static void RunUntil(LastLifeLostSequence sequence, LastLifeLostPhase phase)
    {
        for (var tick = 0; tick < TicksEnough && sequence.Phase != phase; tick++)
            sequence.Update(new GameTime());

        Assert.Equal(phase, sequence.Phase);
    }
}
