using Robotron2084.Audio.Models;
using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Events.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.Session.RobotSpeech;

/// <summary>The robots say INTRUDER ALERT INTRUDER ALERT as the EvilOttos arrive, and not for anything else.</summary>
[Collection("SoundFacade")]
public sealed class EvilOttosArrivedSpeechListenerTests : IDisposable
{
    private readonly FakeSpeechVoice _voice = new() { TicksPerLine = 1 };

    /// <summary>Gives each test its own speech service, listened to by a fake voice.</summary>
    public EvilOttosArrivedSpeechListenerTests()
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
    [InlineData(GameEventKind.EvilOttosArrived, true)]
    [InlineData(GameEventKind.WaveStarted, false)]
    public void OnlyTheirArrivalIsSpokenOf(GameEventKind gameEventKind, bool isSpokenOf)
    {
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, new FakeInputSource());

        new EvilOttosArrivedSpeechListener(gameSession).Handle(new GameEvent(gameEventKind, IntVector2.Zero));

        Assert.Equal(isSpokenOf, Speech.IsBusy());
    }

    [Fact]
    public void TheySayIntruderAlertTwice_OverWhateverIsBeingSaid()
    {
        var said = new List<(SpeechPriority Priority, BerzerkWord[] Words)>();
        var robotTaunts = new RobotTaunts(new Random(1), () => true, () => false, (_, priority, words) => said.Add((priority, [.. words])));

        robotTaunts.SayEvilOttosArrived();

        var (priority, words) = Assert.Single(said);
        Assert.Equal(SpeechPriority.Important, priority);
        Assert.Equal([BerzerkWord.Intruder, BerzerkWord.Alert, BerzerkWord.Pause, BerzerkWord.Intruder, BerzerkWord.Alert], words);
    }
}
