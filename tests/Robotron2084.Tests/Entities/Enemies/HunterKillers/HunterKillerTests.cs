using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.HunterKillers;

/// <summary>How the hunter killer comes in, flies, fires and is destroyed (port only; notes §175).</summary>
public sealed class HunterKillerTests
{
    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact]
    public void ItTakesALotOfLasers_AndOnlyTheOneThatDestroysItScores()
    {
        var playField = CreateLiveField();
        var hunterKiller = AddHunterKiller(playField);

        for (var hit = 1; hit < HunterKillerTuning.HitsToDestroy; hit++)
            LaserHits.Hit(playField, hunterKiller, EnemyKind.HunterKiller);

        Assert.True(hunterKiller.IsAlive());
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);

        LaserHits.Hit(playField, hunterKiller, EnemyKind.HunterKiller);

        Assert.False(hunterKiller.IsAlive());
        Assert.Equal(ScoreValues.HunterKiller, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
    }

    [Fact]
    public void ItFiresOnlyOnceItIsInside_AndThenStaysInsideTheWall()
    {
        var playField = CreateLiveField();
        var hunterKiller = AddHunterKiller(playField);
        while (hunterKiller.IsComingIn)
        {
            Assert.Empty(playField.PlayfieldEntities.HunterKillerLasers);
            playField.Update(OneTick);
        }

        var lasersSeen = new HashSet<IEntity>();
        for (var tick = 0; tick < 20 * ArcadeClock.PortTicksPerSecond; tick++)
        {
            playField.Update(OneTick);
            lasersSeen.UnionWith(playField.PlayfieldEntities.HunterKillerLasers.GetAlive());
            Assert.True(playField.GetPlayfieldBounds().Contains(hunterKiller.GetBounds()));
        }

        const int ticks = 20 * ArcadeClock.PortTicksPerSecond;
        Assert.InRange(lasersSeen.Count, (ticks / HunterKillerTuning.MaxTicksBetweenShots) - 1, ticks / HunterKillerTuning.MinTicksBetweenShots);
    }

    [Theory]
    [InlineData(5, 2, WalkSequence.Right)]
    [InlineData(-5, 2, WalkSequence.Left)]
    [InlineData(1, 4, WalkSequence.Down)]
    [InlineData(1, -4, WalkSequence.Up)]
    [InlineData(0, 0, WalkSequence.Up)]
    public void ItFacesTheWayItIsMostlyFlying(int velocityX, int velocityY, WalkSequence expected)
    {
        Assert.Equal(expected, HunterKiller.GetWalkSequenceForFlight(new IntVector2(velocityX, velocityY), WalkSequence.Up));
    }

    private static HunterKiller AddHunterKiller(PlayField playField)
    {
        var bounds = playField.GetPlayfieldBounds();
        var hunterKiller = new HunterKiller(playField.EntityParams, new IntVector2(bounds.Center.X, bounds.Y));
        playField.PlayfieldEntities.HunterKillers.Add(hunterKiller);
        return hunterKiller;
    }

    private static PlayField CreateLiveField()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(8)).WithSeed(1).Build();
        playField.SkipWaveStart();
        return playField;
    }
}
