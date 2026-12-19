using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Xunit;

namespace Robotron2084.Tests.Audio.Models;

/// <summary>An important line stops what is being said and is heard at once; anything else waits its turn.</summary>
public sealed class SpeechPriorityTests
{
    private readonly FakeSpeechVoice _voice = new() { TicksPerLine = 10 };
    private readonly SpeechChannel _speechChannel;

    public SpeechPriorityTests()
    {
        _speechChannel = new SpeechChannel(_voice);
    }

    [Fact]
    public void AnImportantLine_StopsANormalLine_DropsWhatIsWaiting_AndIsSpokenNext()
    {
        _speechChannel.Say("KILL");
        _speechChannel.Tick();
        _speechChannel.Say("IT");

        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        Assert.Equal(1, _voice.StopCount);
        Assert.Equal(["KILL", "GOT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void AfterAnImportantLineCutsIn_AnotherImportantLineWaitsBehindIt_EvenIfTheVoiceIsSlowToStop()
    {
        var slowToStopVoice = new FakeSpeechVoice { TicksPerLine = 10, StopsAtOnce = false };
        var speechChannel = new SpeechChannel(slowToStopVoice);
        speechChannel.Say("KILL");
        speechChannel.Tick();

        speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        speechChannel.Say("THE", speechPriority: SpeechPriority.Important);
        for (var tick = 0; tick < 30; tick++)
        {
            slowToStopVoice.Tick();
            speechChannel.Tick();
        }

        Assert.Equal(1, slowToStopVoice.StopCount);
        Assert.Equal(["KILL", "GOT", "THE"], slowToStopVoice.SpokenLineNames);
    }

    [Fact]
    public void AnImportantLine_DoesNotStopAnotherImportantLine()
    {
        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        _speechChannel.Say("THE", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        Assert.Equal(0, _voice.StopCount);
        Assert.Equal(["GOT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void ANormalLine_WaitsBehindAnImportantOne()
    {
        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        _speechChannel.Say("KILL");
        _speechChannel.Tick();

        Assert.Equal(0, _voice.StopCount);
        Assert.Equal(["GOT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void AnImportantLine_EndsASilenceThatIsBeingWaitedOut()
    {
        _speechChannel.Wait(30);
        _speechChannel.Tick();

        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        Assert.Equal(["GOT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void WhenNothingIsBeingSaid_AnImportantLineStopsNothing()
    {
        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        Assert.Equal(0, _voice.StopCount);
        Assert.Equal(["GOT"], _voice.SpokenLineNames);
    }

    [Fact]
    public void ANormalLine_QueuedBehindAnImportantOne_DoesNotKeepTheChannelImportantOnceItIsSpeaking()
    {
        _speechChannel.Say("GOT", speechPriority: SpeechPriority.Important);
        _speechChannel.Say("KILL");
        _speechChannel.Tick();
        for (var tick = 0; tick < 11; tick++)
        {
            _voice.Tick();
            _speechChannel.Tick();
        }

        _speechChannel.Say("THE", speechPriority: SpeechPriority.Important);
        _speechChannel.Tick();

        Assert.Equal(1, _voice.StopCount);
        Assert.Equal(["GOT", "KILL", "THE"], _voice.SpokenLineNames);
    }
}
