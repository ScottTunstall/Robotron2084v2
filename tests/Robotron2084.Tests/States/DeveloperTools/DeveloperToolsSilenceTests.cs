using Robotron2084.Audio;
using Robotron2084.Session.Models;
using Robotron2084.States.DeveloperTools;
using Robotron2084.Tests.Audio;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>Opening the DEVELOPER TOOLS page stops every sound and all the speech, and drops whatever was waiting. Port only.</summary>
[Collection("SoundFacade")]
public sealed class DeveloperToolsSilenceTests : IDisposable
{
    /// <summary>Ticks to listen for, after the page opens: longer than the sounds and lines these tests use.</summary>
    private const int TicksToListen = 600;

    private readonly RecordingSink _recordingSink = new();
    private readonly FakeSpeechVoice _speechVoice = new();
    private readonly bool _wasAttractMuted = Sound.AttractMuted;
    private readonly bool _wasEnabled = Sound.Enabled;

    /// <summary>Listens to the shared sound and speech services.</summary>
    public DeveloperToolsSilenceTests()
    {
        Sound.AttractMuted = false;
        Sound.Enabled = true;
        Sound.Initialise(_recordingSink);
        Speech.AttractMuted = false;
        Speech.Initialise(_speechVoice);
    }

    /// <summary>Leaves the shared services as they were before each test.</summary>
    public void Dispose()
    {
        Sound.Shutdown();
        Sound.Enabled = _wasEnabled;
        Sound.AttractMuted = _wasAttractMuted;
        Speech.ResetForTesting();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingFromBefore_IsHeardOnThePage(bool isGamePaused)
    {
        Sound.PlayTransporter();
        Sound.PlayWaveEnd();
        Speech.Say("FIRST");
        Speech.Say("SECOND");
        Tick(3);
        SetPaused(isGamePaused);

        OpenDeveloperTools();
        SetPaused(false);
        var soundsSentBefore = _recordingSink.Sends.Count;
        Tick(TicksToListen);

        Assert.Equal(1, _recordingSink.StopCount);
        Assert.Equal(soundsSentBefore, _recordingSink.Sends.Count);
        Assert.False(Sound.IsTransporterRunning());
        Assert.False(Sound.IsWaveEndMusicPlaying());
        Assert.False(Speech.IsBusy());
        Assert.Equal(["FIRST"], _speechVoice.SpokenLineNames);
    }

    [Fact]
    public void ASoundAskedForOnThePage_IsStillHeard()
    {
        Sound.PlayWaveEnd();
        Tick(3);
        OpenDeveloperTools();
        var soundsSentBefore = _recordingSink.Sends.Count;

        Sound.Play(SoundTables.PlayerLaser);
        Tick(3);

        Assert.True(_recordingSink.Sends.Count > soundsSentBefore);
    }

    private static void OpenDeveloperTools()
    {
        _ = new DeveloperToolsState(HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), GameStyle.Classic));
    }

    /// <summary>Pauses or resumes both services, as the app shell does.</summary>
    private static void SetPaused(bool isPaused)
    {
        Sound.SetPaused(isPaused);
        Speech.SetPaused(isPaused);
    }

    /// <summary>Lets ticks pass for both services and the voice.</summary>
    private void Tick(int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            Sound.Tick();
            Speech.Tick();
            _speechVoice.Tick();
        }
    }
}
