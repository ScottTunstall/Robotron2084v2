using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Terminators;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Terminators;

/// <summary>How the Terminator walks, how much it takes to destroy it, and whom it hurts (port only; notes §175).</summary>
public sealed class TerminatorTests
{
    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact]
    public void ItTakesSeveralLasers_AndOnlyTheOneThatDestroysItScores()
    {
        var playField = CreateLiveField();
        var terminator = AddTerminator(playField, new IntVector2(100, 100));

        for (var hit = 1; hit < TerminatorTuning.HitsToDestroy; hit++)
        {
            Hit(playField, terminator);
            Assert.True(terminator.IsAlive());
            Assert.Equal(0, GetScore(playField));
        }

        Hit(playField, terminator);

        Assert.False(terminator.IsAlive());
        Assert.Equal(ScoreValues.Terminator, GetScore(playField));
        Assert.Single(playField.PlayfieldEntities.Explosions);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ItWalksUntilItReachesAPlayerWhoStandsStill(int seed)
    {
        var playField = CreateLiveField(seed);
        var bounds = playField.GetPlayfieldBounds();
        var terminator = AddTerminator(playField, new IntVector2(bounds.X, bounds.Y));
        var reach = ScreenSize.ToPortPixelsFromArcadePixels(40);

        for (var tick = 0; tick < 120 * ArcadeClock.PortTicksPerSecond; tick++)
        {
            playField.Update(OneTick);
            Assert.True(bounds.Contains(terminator.GetBounds()));
            if (terminator.Position.GetManhattanDistance(playField.Player.Position) < reach)
                return;
        }

        Assert.Fail("It never got near the player.");
    }

    [Fact]
    public void ItsStepsAreHalfAsLongAsAHulks()
    {
        var playField = CreateLiveField();
        var terminator = AddTerminator(playField, new IntVector2(100, 100));
        HashSet<int> sidewaysSteps = [];
        HashSet<int> verticalSteps = [];

        for (var tick = 0; tick < 20 * ArcadeClock.PortTicksPerSecond; tick++)
        {
            var before = terminator.Position;
            terminator.Update(OneTick, playField);
            sidewaysSteps.Add(Math.Abs(terminator.Position.X - before.X));
            verticalSteps.Add(Math.Abs(terminator.Position.Y - before.Y));
        }

        const int hulkShortStep = 3;
        const int hulkLongStep = 4;
        const int hulkVerticalStep = 2;
        Assert.Equal([0, ScreenSize.ToPortPixelsFromArcadePixels(hulkShortStep) / 2, ScreenSize.ToPortPixelsFromArcadePixels(hulkLongStep) / 2],
            sidewaysSteps.Order());
        Assert.Equal([0, ScreenSize.ToPortPixelsFromArcadePixels(hulkVerticalStep) / 2], verticalSteps.Order());
    }

    [Fact]
    public void ItKillsAPlayerItTouches_ButNotTheFamily()
    {
        var playField = CreateLiveField();
        var familyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), playField.Player.Position + new IntVector2(20, 0), FamilyMemberKind.Mikey);
        playField.PlayfieldEntities.FamilyList.Add(familyMember);
        AddTerminator(playField, playField.Player.Position + new IntVector2(10, 0));

        playField.Update(OneTick);

        Assert.False(playField.Player.IsAlive());
        Assert.Empty(playField.PlayfieldEntities.Skulls);
    }

    [Theory]
    [InlineData(Direction8.Left, WalkSequence.Left)]
    [InlineData(Direction8.Right, WalkSequence.Right)]
    [InlineData(Direction8.Up, WalkSequence.Up)]
    [InlineData(Direction8.Down, WalkSequence.Down)]
    public void ItShowsTheWalkForTheWayItFaces(Direction8 way, WalkSequence expected)
    {
        var terminator = new Terminator(TestEntityParams.Create(new Random(1)), new IntVector2(100, 100), 8);

        terminator.Face(way);

        Assert.Equal(expected, terminator.WalkSequence);
    }

    private static Terminator AddTerminator(PlayField playField, IntVector2 position)
    {
        var terminator = new Terminator(playField.EntityParams, position, playField.WaveParams.HulkBeatIntervalArcadeFrames);
        playField.PlayfieldEntities.Terminators.Add(terminator);
        return terminator;
    }

    private static PlayField CreateLiveField(int seed = 1)
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(8)).WithPlayerInvincible(false).WithSeed(seed).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static int GetScore(PlayField playField)
    {
        return playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score;
    }

    private static void Hit(PlayField playField, IEntity target)
    {
        LaserHits.Hit(playField, target, EnemyKind.Terminator);
    }
}
