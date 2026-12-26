using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core.Models;
using Robotron2084.Events.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>The robots count down the last ten seconds of a wave's time limit, and say nothing before that.</summary>
[Collection("SoundFacade")]
public sealed class TimeLimitCountdownSpeechListenerTests : IDisposable
{
    private readonly FakeSpeechVoice _voice = new() { TicksPerLine = 1 };

    /// <summary>Gives each test its own speech service, listened to by a fake voice.</summary>
    public TimeLimitCountdownSpeechListenerTests()
    {
        Speech.Initialise(_voice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Theory]
    [InlineData(GameEventKind.TimeLimitSecondStarted, 11, false)]
    [InlineData(GameEventKind.TimeLimitSecondStarted, 10, true)]
    [InlineData(GameEventKind.TimeLimitSecondStarted, 1, true)]
    [InlineData(GameEventKind.WaveStarted, null, false)]
    public void OnlyTheLastTenSecondsAreSpoken(GameEventKind gameEventKind, int? secondsLeft, bool isSpoken)
    {
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, new FakeInputSource());

        new TimeLimitCountdownSpeechListener(gameSession).Handle(new GameEvent(gameEventKind, IntVector2.Zero, SecondsLeft: secondsLeft));

        Assert.Equal(isSpoken, Speech.IsBusy());
    }

    [Fact]
    public void EachSecondIsItsOwnNumber_FromTenDownToOne_OverWhateverIsBeingSaid()
    {
        var said = new List<(SpeechPriority Priority, BerzerkWord Word)>();
        var robotTaunts = new RobotTaunts(new Random(1), () => true, () => false, (_, priority, words) => said.Add((priority, Assert.Single(words))));

        for (var secondsLeft = 30; secondsLeft >= 0; secondsLeft--)
            robotTaunts.SaySecondsLeft(secondsLeft);

        Assert.Equal(
            [
                BerzerkWord.Ten, BerzerkWord.Nine, BerzerkWord.Eight, BerzerkWord.Seven, BerzerkWord.Six, BerzerkWord.Five, BerzerkWord.Four,
                BerzerkWord.Three, BerzerkWord.Two, BerzerkWord.One
            ],
            said.Select(line => line.Word));
        Assert.All(said, line => Assert.Equal(SpeechPriority.Important, line.Priority));
    }
}
