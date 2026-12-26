using Robotron2084.Audio;
using Robotron2084.States.Menus;
using Robotron2084.States.Menus.Models;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>Each volume on the SOUND SETTINGS page has a sample of what it controls (port only).</summary>
[Collection("SoundFacade")]
public sealed class VolumePreviewTests : IDisposable
{
    private readonly FakeSpeechVoice _generalVoice = new();
    private readonly RecordingSink _sink = new();
    private readonly FakeSpeechVoice _voice = new();
    private readonly bool _wasAttractMuted = Sound.AttractMuted;
    private readonly bool _wasEnabled = Sound.Enabled;

    /// <summary>Gives each test its own sound and speech, listened to by fakes.</summary>
    public VolumePreviewTests()
    {
        Sound.Initialise(_sink);
        Sound.Enabled = true;
        Sound.AttractMuted = false;
        Speech.Initialise(_voice, _generalVoice);
    }

    /// <summary>Leaves the shared sound and speech as they were before each test.</summary>
    public void Dispose()
    {
        Sound.Shutdown();
        Sound.Enabled = _wasEnabled;
        Sound.AttractMuted = _wasAttractMuted;
        Speech.ResetForTesting();
    }

    [Fact]
    public void TheBerzerkSpeech_SaysIntruderAlertTwice()
    {
        Play(SettingsRow.BerzerkSpeechVolume);
        LetTheSpeechFinish();

        Assert.Equal(["INTRUDER", "ALERT", "INTRUDER", "ALERT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void TheGorfSpeech_SaysLongLiveGorf()
    {
        Play(SettingsRow.GorfSpeechVolume);
        LetTheSpeechFinish();

        Assert.Equal(["LONGLIVEGORF"], _voice.SpokenLineNames);
        Assert.Empty(_sink.Sends);
    }

    [Fact]
    public void TheGeneralSpeech_SaysDenied_AndStartsAfreshWhenPlayedAgain()
    {
        Play(SettingsRow.GeneralSpeechVolume);
        Speech.Tick();
        Play(SettingsRow.GeneralSpeechVolume);
        Speech.Tick();

        Assert.Equal(["DENIED", "DENIED"], _generalVoice.SpokenLineNames);
        Assert.Empty(_voice.SpokenLineNames);
        Assert.Empty(_sink.Sends);
    }

    [Theory]
    [InlineData(SettingsRow.MasterVolume)]
    [InlineData(SettingsRow.EffectsVolume)]
    public void TheOtherVolumes_PlayASound_AndStopTheSpeech(SettingsRow volumeRow)
    {
        Play(SettingsRow.BerzerkSpeechVolume);
        Speech.Tick();

        Play(volumeRow);
        Sound.Tick();

        Assert.NotEmpty(_sink.Sends);
        Assert.False(Speech.IsBusy());
        Assert.Equal(["INTRUDER"], _voice.SpokenLineNames);
    }

    [Fact]
    public void PlayingASampleAgain_StartsItAfresh_RatherThanWaitingForTheLast()
    {
        Play(SettingsRow.GorfSpeechVolume);
        Speech.Tick();
        Play(SettingsRow.GorfSpeechVolume);
        Speech.Tick();

        Assert.Equal(["LONGLIVEGORF", "LONGLIVEGORF"], _voice.SpokenLineNames);
    }

    [Fact]
    public void ARowThatIsNotAVolume_IsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Play(SettingsRow.AttractSound));
    }

    private static void Play(SettingsRow volumeRow)
    {
        VolumePreview.Play(volumeRow, new Random(1));
    }

    private void LetTheSpeechFinish()
    {
        const int maximumTicks = 1000;
        for (var tick = 0; tick < maximumTicks && Speech.IsBusy(); tick++)
        {
            Speech.Tick();
            _voice.Tick();
        }

        Assert.False(Speech.IsBusy());
    }
}
