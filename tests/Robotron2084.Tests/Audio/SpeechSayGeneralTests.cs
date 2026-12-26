using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Xunit;

namespace Robotron2084.Tests.Audio;

/// <summary>The general speech has a voice to itself, so it and the robots do not wait for each other (port only).</summary>
[Collection("SoundFacade")]
public sealed class SpeechSayGeneralTests : IDisposable
{
    private readonly FakeSpeechVoice _generalVoice = new();
    private readonly FakeSpeechVoice _robotVoice = new();

    /// <summary>Gives each test its own speech service, listened to by fake voices.</summary>
    public SpeechSayGeneralTests()
    {
        Speech.Initialise(_robotVoice, _generalVoice);
        Speech.AttractMuted = false;
    }

    /// <summary>Leaves the shared speech service as it was before each test.</summary>
    public void Dispose()
    {
        Speech.ResetForTesting();
    }

    [Fact]
    public void ItIsSaidAtOnce_WhileARobotIsSpeaking()
    {
        Speech.SayBerzerk(BerzerkWord.Intruder, BerzerkWord.Alert);
        Speech.Tick();

        Speech.SayGeneral(GeneralLine.Denied);
        Speech.Tick();

        Assert.True(_robotVoice.IsSpeaking());
        Assert.Equal(["DENIED"], _generalVoice.SpokenLineNames);
    }

    [Fact]
    public void AskedForAgainWhileItIsBeingSaid_ItIsNotSaidTwice()
    {
        Speech.SayGeneral(GeneralLine.Denied);
        Speech.Tick();
        Speech.SayGeneral(GeneralLine.Denied);
        for (var tick = 0; tick < 10; tick++)
        {
            _generalVoice.Tick();
            Speech.Tick();
        }

        Assert.Equal(["DENIED"], _generalVoice.SpokenLineNames);
        Assert.False(Speech.IsBusy());
    }

    [Fact]
    public void TheSpeechIsBusyWhileItIsBeingSaid_UntilItIsStopped()
    {
        Speech.SayGeneral(GeneralLine.Denied);
        Speech.Tick();
        Assert.True(Speech.IsBusy());

        Speech.Stop();

        Assert.False(Speech.IsBusy());
    }

    [Fact]
    public void APause_HoldsIt()
    {
        Speech.SetPaused(true);
        Assert.True(_generalVoice.IsHeld);

        Speech.SetPaused(false);
        Assert.False(_generalVoice.IsHeld);
    }

    [Fact]
    public void ItIsNotSaidOnTheAttractPagesWhenTheirSoundIsOff()
    {
        Speech.AttractMuted = true;
        Speech.SayGeneral(GeneralLine.Denied);
        Speech.AttractMuted = false;
        Speech.Tick();

        Assert.Empty(_generalVoice.SpokenLineNames);
    }

    [Fact]
    public void EveryGeneralLine_HasASample()
    {
        Assert.Equal(SpeechFolders.GetLineNames(SpeechFolders.Game).Order(),
            Enum.GetNames<GeneralLine>().Select(name => name.ToUpperInvariant()).Order());
    }
}
