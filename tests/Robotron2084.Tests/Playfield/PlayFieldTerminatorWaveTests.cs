using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>When the Terminators and the hunter killer of a Terminator wave come in, and when the wave is won (port only; notes §175).</summary>
public sealed class PlayFieldTerminatorWaveTests
{
    /// <summary>Long enough for a door to open and all its Terminators to come through.</summary>
    private const int TicksForDoor = 150;

    private static readonly WaveParams TerminatorWave = new(8, TerminatorWave: TerminatorWaveParams.Full);

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Fact]
    public void TheWavesStartWithTwoTerminators_AndEachGroupIsBiggerThanTheLast()
    {
        Assert.Equal(2, TerminatorTuning.GroupSizes[0]);
        Assert.Equal(TerminatorTuning.GroupSizes.Length - 1, TerminatorTuning.SecondsBetweenGroups.Length);
        Assert.All(TerminatorTuning.GroupSizes.Zip(TerminatorTuning.GroupSizes.Skip(1)), pair => Assert.True(pair.Second > pair.First));
    }

    [Fact]
    public void TheFirstTwoTerminatorsComeInAsTheWaveStarts()
    {
        var playField = CreateField(TerminatorWave);
        Assert.Empty(playField.PlayfieldEntities.Terminators);

        Update(playField, ArcadeClock.PortTicksPerSecond * 3 / 2);

        Assert.Equal(2, playField.PlayfieldEntities.Terminators.CountAlive());
    }

    [Fact]
    public void EachGroupComesInAfterItsWait()
    {
        var playField = CreateField(TerminatorWave);
        var groupStartsAt = 0;
        var terminatorsSoFar = TerminatorTuning.GroupSizes[0];

        for (var group = 1; group < TerminatorTuning.GroupSizes.Length; group++)
        {
            var wait = TerminatorTuning.SecondsBetweenGroups[group - 1] * ArcadeClock.PortTicksPerSecond;
            groupStartsAt += wait;
            Update(playField, wait);
            Assert.Equal(terminatorsSoFar, playField.PlayfieldEntities.Terminators.CountAlive());

            terminatorsSoFar += TerminatorTuning.GroupSizes[group];
        }

        Update(playField, TicksForDoor + ArcadeClock.PortTicksPerSecond);
        Assert.Equal(64 * ArcadeClock.PortTicksPerSecond, groupStartsAt);
        Assert.Equal(terminatorsSoFar, playField.PlayfieldEntities.Terminators.CountAlive());
    }

    [Fact]
    public void TheHunterKillerComesDownThroughTheTopWall_30SecondsIn()
    {
        var playField = CreateField(TerminatorWave);

        Update(playField, 30 * ArcadeClock.PortTicksPerSecond);
        Assert.Empty(playField.PlayfieldEntities.HunterKillers);

        Update(playField, WallDoorTuning.OpenTicks + 2);
        var hunterKiller = Assert.Single(playField.PlayfieldEntities.HunterKillers);
        Assert.True(hunterKiller.IsComingIn);
        Assert.True(hunterKiller.Position.Y < playField.GetPlayfieldBounds().Y);

        Update(playField, 2 * ArcadeClock.PortTicksPerSecond);
        Assert.False(hunterKiller.IsComingIn);
        Assert.True(playField.GetPlayfieldBounds().Contains(hunterKiller.GetBounds()));
    }

    [Fact]
    public void TheWaveIsNotWonUntilEveryoneHasComeInAndBeenDestroyed()
    {
        var playField = CreateField(TerminatorWave);
        var terminatorsKilled = 0;
        var hunterKillersKilled = 0;
        var ticks = 0;

        while (!playField.IsWaveCleared() && ticks < 100 * ArcadeClock.PortTicksPerSecond)
        {
            Update(playField, 1);
            ticks++;
            foreach (var terminator in playField.PlayfieldEntities.Terminators.GetAlive())
            {
                terminator.Kill();
                terminatorsKilled++;
            }

            foreach (var hunterKiller in playField.PlayfieldEntities.HunterKillers.GetAlive())
            {
                hunterKiller.Kill();
                hunterKillersKilled++;
            }
        }

        Assert.True(playField.IsWaveCleared());
        Assert.Equal(TerminatorTuning.GroupSizes.Sum(), terminatorsKilled);
        Assert.Equal(1, hunterKillersKilled);
        Assert.InRange(ticks, 64 * ArcadeClock.PortTicksPerSecond, 70 * ArcadeClock.PortTicksPerSecond);
    }

    [Fact]
    public void TheRobotsLeftToKill_CountThoseStillToCome()
    {
        var playField = CreateField(TerminatorWave);
        var everyone = TerminatorTuning.GroupSizes.Sum() + 1;

        for (var second = 0; second < 40; second++)
        {
            Assert.Equal(everyone, playField.CountRobotsThatCanBeKilledLeft());
            Update(playField, ArcadeClock.PortTicksPerSecond);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(45)]
    [InlineData(150)]
    [InlineData(1000)]
    [InlineData(1801)]
    [InlineData(1810)]
    [InlineData(2000)]
    public void AfterADeath_NobodyIsOnThePlayfield_AndEveryoneLeftComesInAgainFromTheFirstSmallGroup(int ticksPlayed)
    {
        var playField = CreateField(TerminatorWave);
        Update(playField, ticksPlayed);

        var nextLife = CreateField(playField.GetWaveParamsForNextLife());

        Assert.Equal(TerminatorTuning.GroupSizes.Sum() + 1, nextLife.CountRobotsThatCanBeKilledLeft());
        Assert.Empty(nextLife.PlayfieldEntities.Terminators);
        Assert.Empty(nextLife.PlayfieldEntities.HunterKillers);

        Update(nextLife, ArcadeClock.PortTicksPerSecond * 3 / 2);
        Assert.Equal(TerminatorTuning.GroupSizes[0], nextLife.PlayfieldEntities.Terminators.CountAlive());
    }

    [Fact]
    public void AfterADeath_ThoseDestroyedStayGone()
    {
        var playField = CreateField(TerminatorWave);
        Update(playField, 34 * ArcadeClock.PortTicksPerSecond);
        Assert.Single(playField.PlayfieldEntities.HunterKillers).Kill();
        playField.PlayfieldEntities.Terminators[0].Kill();

        var terminatorWave = playField.GetWaveParamsForNextLife().TerminatorWave;

        Assert.Equal(new TerminatorWaveParams(TerminatorTuning.GroupSizes.Sum() - 1, false), terminatorWave);
    }

    [Fact]
    public void OneTerminatorLeft_ComesInOnItsOwn()
    {
        var playField = CreateField(new WaveParams(8, TerminatorWave: new TerminatorWaveParams(1, false)));

        Update(playField, 10 * ArcadeClock.PortTicksPerSecond);

        Assert.Single(playField.PlayfieldEntities.Terminators);
    }

    [Fact]
    public void AHunterKillerWithNobodyElseLeft_ComesInAtOnce()
    {
        var playField = CreateField(new WaveParams(8, TerminatorWave: new TerminatorWaveParams(0, true)));

        Update(playField, WallDoorTuning.OpenTicks + 2);

        Assert.Single(playField.PlayfieldEntities.HunterKillers);
    }

    [Fact]
    public void NoOtherWaveHasAnythingFromATerminatorWave()
    {
        var playField = CreateField(new WaveParams(8, HulkCount: 1));

        Update(playField, 40 * ArcadeClock.PortTicksPerSecond);

        Assert.Empty(playField.PlayfieldEntities.Terminators);
        Assert.Empty(playField.PlayfieldEntities.HunterKillers);
        Assert.Null(playField.GetWaveParamsForNextLife().TerminatorWave);
    }

    [Fact]
    public void WithTwoPlayersAtOnce_EveryRobotStaysWhenBothDie_AndEachPlayerComesBackProtected()
    {
        var playField = new PlayFieldBuilder().WithParameters(TerminatorWave).WithSeed(5)
            .WithSecondPlayer(new PlayerStateParams(new FakeInputSource(), new LivesCounter(3), new ScoreBoard(0))).Build();
        playField.SkipWaveStart();
        Update(playField, 34 * ArcadeClock.PortTicksPerSecond);
        var robots = playField.PlayfieldEntities.Terminators.Where(terminator => terminator.IsAlive()).ToArray();
        var hunterKiller = Assert.Single(playField.PlayfieldEntities.HunterKillers);
        Assert.NotEmpty(robots);

        foreach (var player in playField.Players)
            player.StartDeathForTesting();

        Update(playField, 1);
        for (var tick = 0; tick < 1000 && !playField.Players.Any(player => player.IsAlive()); tick++)
        {
            Assert.All(robots, robot => Assert.True(robot.IsAlive()));
            Assert.True(hunterKiller.IsAlive());
            Update(playField, 1);
        }

        Assert.All(playField.Players, player => Assert.True(player.IsAlive() && player.IsInvincible()));
    }

    private static PlayField CreateField(WaveParams waveParams)
    {
        var playField = new PlayFieldBuilder().WithParameters(waveParams).WithSeed(5).Build();
        playField.SkipWaveStart();
        return playField;
    }

    private static void Update(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(OneTick);
    }
}
