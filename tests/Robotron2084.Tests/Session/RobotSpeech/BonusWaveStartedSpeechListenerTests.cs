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

/// <summary>The robots say "BONUS WAVE" as a bonus wave starts, and not as any other wave does.</summary>
[Collection("SoundFacade")]
public sealed class BonusWaveStartedSpeechListenerTests : IDisposable
{
    /// <summary>The longest the tests wait for the speech to finish, in ticks.</summary>
    private const int MaximumTicks = 200;

    private readonly FakeSpeechVoice _voice = new() { TicksPerLine = 1 };

    /// <summary>Gives each test its own speech service, listened to by a fake voice.</summary>
    public BonusWaveStartedSpeechListenerTests()
    {
        Speech.Initialise(_voice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Fact]
    public void ABonusWaveStarting_SaysBonusWave()
    {
        Handle(GameEventKind.BonusWaveStarted);

        Assert.Equal(["BONUS", "WAVE"], _voice.SpokenLineNames);
    }

    [Fact]
    public void ItIsSaidInADeeperVoiceThanTheSamples_AtFullVolume()
    {
        Handle(GameEventKind.BonusWaveStarted);

        Assert.All(_voice.SpokenPitchOctaves, pitchOctaves => Assert.Equal(BerzerkVoice.GetPitchOctaves(BerzerkVoice.BonusWavePitch), pitchOctaves));
        Assert.All(_voice.SpokenPitchOctaves, pitchOctaves => Assert.True(pitchOctaves < 0f));
        Assert.All(_voice.SpokenVolumeShares, volumeShare => Assert.Equal(1f, volumeShare));
    }

    [Fact]
    public void AnyOtherWaveStarting_SaysNothing()
    {
        Handle(GameEventKind.WaveStarted);

        Assert.Empty(_voice.SpokenLineNames);
    }

    [Fact]
    public void ItIsImportant_AndDoesNotWaitForTheWaveEndMusic()
    {
        var priorities = new List<SpeechPriority>();
        var robotTaunts = new RobotTaunts(new Random(1), () => true, () => true, (_, priority, _) => priorities.Add(priority));

        robotTaunts.SayBonusWaveStarted();

        Assert.Equal([SpeechPriority.Important], priorities);
    }

    private void Handle(GameEventKind gameEventKind)
    {
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, new FakeInputSource());
        new BonusWaveStartedSpeechListener(gameSession).Handle(new GameEvent(gameEventKind, IntVector2.Zero));
        for (var tick = 0; tick < MaximumTicks && Speech.IsBusy(); tick++)
        {
            Speech.Tick();
            _voice.Tick();
        }
    }
}
