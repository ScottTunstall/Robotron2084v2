using Robotron2084.Audio;
using Xunit;

namespace Robotron2084.Tests.Audio;

/// <summary>While the game is paused, the sound and the speech stop where they are, and carry on from there afterwards. Port only.</summary>
[Collection("SoundFacade")]
public sealed class PausedSoundTests : IDisposable
{
    /// <summary>How long each test pauses for, in ticks: longer than the sounds and lines it uses.</summary>
    private const int PausedTicks = 600;

    private readonly RecordingSink _recordingSink = new();
    private readonly FakeSpeechVoice _speechVoice = new();
    private readonly bool _wasAttractMuted = Sound.AttractMuted;
    private readonly bool _wasEnabled = Sound.Enabled;

    /// <summary>Listens to the shared sound and speech services.</summary>
    public PausedSoundTests()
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

    [Fact]
    public void WhilePaused_TheBoardIsHeld_AndDoesNotRun()
    {
        Sound.Play(SoundTables.PlayerLaser);
        Tick(2);
        var ticksBeforePause = _recordingSink.TickCount;

        SetPaused(true);
        Tick(PausedTicks);

        Assert.True(_recordingSink.IsHeld);
        Assert.Equal(ticksBeforePause, _recordingSink.TickCount);
    }

    [Fact]
    public void APause_ChangesNeitherTheNumbersSent_NorTheTicksTheyAreSentOn()
    {
        Sound.Play(SoundTables.BrainKill);
        Tick(2);
        SetPaused(true);
        Tick(PausedTicks);
        SetPaused(false);
        Tick(60);
        var pausedSends = _recordingSink.Sends;

        var unpausedSink = new RecordingSink();
        Sound.Initialise(unpausedSink);
        Sound.Play(SoundTables.BrainKill);
        Tick(62);

        Assert.False(_recordingSink.IsHeld);
        Assert.True(pausedSends.Count > 1);
        Assert.Equal(unpausedSink.Sends, pausedSends);
    }

    [Fact]
    public void APause_DoesNotUseUpTheWaveEndMusicsTime()
    {
        Sound.PlayWaveEnd();
        Tick(2);

        SetPaused(true);
        Tick(PausedTicks);
        SetPaused(false);

        Assert.True(Sound.IsWaveEndMusicPlaying());
    }

    [Fact]
    public void WhilePaused_TheLineIsHeld_AndTheNextOneWaitsUntilAfterwards()
    {
        Speech.Say("FIRST");
        Speech.Say("SECOND");
        Tick(1);

        SetPaused(true);
        Tick(PausedTicks);

        Assert.True(_speechVoice.IsHeld);
        Assert.True(Speech.IsBusy());
        Assert.Equal(["FIRST"], _speechVoice.SpokenLineNames);

        SetPaused(false);
        Tick(10);

        Assert.False(_speechVoice.IsHeld);
        Assert.Equal(["FIRST", "SECOND"], _speechVoice.SpokenLineNames);
    }

    [Fact]
    public void ServicesSetUpAgainDuringAPause_AreNotPaused()
    {
        SetPaused(true);

        var recordingSink = new RecordingSink();
        Sound.Initialise(recordingSink);
        Sound.Play(SoundTables.PlayerLaser);
        Tick(2);

        Assert.Single(recordingSink.Sends);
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
