using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>A wave with a time limit ends when its time is up, or when there is nothing left to do, and counts its seconds down (port only; notes §177).</summary>
public sealed class WaveTimeLimitTests
{
    private const int Seconds = 30;

    private static readonly GameTime Tick = new();

    [Fact]
    public void ItEndsWhenItsTimeIsUp_AndNotBefore()
    {
        var playField = CreateLiveRoom();

        Run(playField, (Seconds * ArcadeClock.PortTicksPerSecond) - 1);
        Assert.False(playField.IsWaveCleared());

        Run(playField, 1);
        Assert.True(playField.IsWaveCleared());
        Assert.True(playField.PlayfieldEntities.FamilyList.AnyAlive());
    }

    [Fact]
    public void WithNoRobots_ItEndsAtOnceWhenNobodyIsLeftToRescue()
    {
        var playField = CreateLiveRoom();
        foreach (var familyMember in playField.PlayfieldEntities.FamilyList)
        {
            Assert.False(playField.IsWaveCleared());
            familyMember.Rescue();
        }

        Assert.True(playField.IsWaveCleared());
    }

    [Fact]
    public void WithRobots_ItGoesOnUntilTheyAreDeadToo_OrTheTimeIsUp()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(8, 1, IsSpecialWave: true, TimeLimitInSeconds: 1)).Build();
        playField.SkipWaveStart();
        Assert.False(playField.IsWaveCleared());

        Run(playField, ArcadeClock.PortTicksPerSecond);

        Assert.True(playField.PlayfieldEntities.Grunts.AnyAlive());
        Assert.True(playField.IsWaveCleared());
    }

    [Fact]
    public void TheTimeDoesNotRunUntilTheGameIsLive()
    {
        var playField = CreateRoom(NullGameEvents.Instance);
        while (!playField.IsLive())
        {
            Assert.Equal(Seconds, playField.TimeLimit!.SecondsLeft);
            playField.Update(Tick);
        }

        Run(playField, ArcadeClock.PortTicksPerSecond);

        Assert.Equal(Seconds - 1, playField.TimeLimit!.SecondsLeft);
    }

    [Fact]
    public void ItRaisesEverySecondOnce_FromTheFirstToTheLast()
    {
        var recorder = new SecondsRecorder();
        var playField = CreateRoom(recorder);
        playField.SkipWaveStart();

        Run(playField, (Seconds + 5) * ArcadeClock.PortTicksPerSecond);

        Assert.Equal(Enumerable.Range(1, Seconds).Reverse(), recorder.SecondsLeft);
    }

    [Fact]
    public void TheCountdownIsShownFromTenDown_AndNotBefore()
    {
        var playField = CreateLiveRoom();
        var firstShown = 0;
        while (firstShown == 0 && !playField.TimeLimit!.IsTimeUp())
        {
            Run(playField, 1);
            if (playField.TimeLimit.IsCountdownShown())
                firstShown = playField.TimeLimit.SecondsLeft;
        }

        Assert.Equal(10, firstShown);
    }

    [Fact]
    public void ALifeLostInIt_ComesBackToTheTimeAndTheElectrodesThatWereLeft()
    {
        var playField = CreateLiveRoom();
        Run(playField, 12 * ArcadeClock.PortTicksPerSecond);

        var waveParams = playField.GetWaveParamsForNextLife();

        Assert.Equal(Seconds - 12, waveParams.TimeLimitInSeconds);
        Assert.Equal(ExtendedElectrodeType.Block, waveParams.IndestructibleElectrodeType);
        Assert.Equal(6, waveParams.ElectrodeCount);
    }

    [Fact]
    public void AWaveWithoutATimeLimitHasNoCountdown()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(1, 1)).Build();

        Assert.Null(playField.TimeLimit);
        Assert.Equal(0, playField.GetWaveParamsForNextLife().TimeLimitInSeconds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheCountdownIsInTheMiddleOfThePlayfield(int digitCount)
    {
        var bounds = PlayFieldBuilder.DefaultBounds;

        var digits = ArcadeText.GetBackgroundDigitBounds(digitCount, new Point(6, 6), bounds);

        // A digit's last column is blank.
        var blankWidth = digits[0].Width / 6;
        Assert.Equal(digitCount, digits.Count);
        Assert.Equal(bounds.Center.X, (digits[0].Left + digits[^1].Right - blankWidth) / 2);
        Assert.Equal(bounds.Center.Y, digits[0].Center.Y);
    }

    private static PlayField CreateLiveRoom()
    {
        var playField = CreateRoom(NullGameEvents.Instance);
        playField.SkipWaveStart();
        return playField;
    }

    private static PlayField CreateRoom(IGameEvents gameEvents)
    {
        // The player starts well away from everyone and does not move, but the family walk about, so there are plenty.
        var waveParams = new WaveParams(8, ElectrodeCount: 6, MommyCount: 14, DaddyCount: 12, MikeyCount: 14, IndestructibleElectrodeType: ExtendedElectrodeType.Block,
            IsSpecialWave: true, TimeLimitInSeconds: Seconds);
        return new PlayFieldBuilder().WithParameters(waveParams).WithGameEvents(gameEvents).Build();
    }

    private static void Run(PlayField playField, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            playField.Update(Tick);
    }

    /// <summary>Notes the seconds left each time a second begins.</summary>
    private sealed class SecondsRecorder : IGameEvents
    {
        public List<int> SecondsLeft { get; } = [];

        public void Raise(GameEvent gameEvent)
        {
            if (gameEvent.Kind == GameEventKind.TimeLimitSecondStarted)
                SecondsLeft.Add(gameEvent.SecondsLeft!.Value);
        }
    }
}
