using Robotron2084.Audio;

namespace Robotron2084.Tests.Audio;

/// <summary>A sink for sequencer tests: records each sound number sent, where it is heard, and the tick it went out on.</summary>
internal sealed class RecordingSink : IAudioSink
{
    private int _tick;

    /// <summary>Every sound number sent, in order, with its pan and the tick (counting from 1) it was sent on.</summary>
    public List<(int SoundNumber, float Pan, int Tick)> Sends { get; } = [];

    /// <summary>True from <see cref="Pause" /> until <see cref="Resume" />.</summary>
    public bool IsHeld { get; private set; }

    /// <summary>How many times active audio was stopped.</summary>
    public int StopCount { get; private set; }

    /// <summary>What <see cref="IsPlaying" /> says. It is false unless a test sets it, because this sink only records.</summary>
    public bool IsSoundPlaying { get; set; }

    /// <summary>Says what the test has set.</summary>
    public bool IsPlaying() => IsSoundPlaying;

    public void Pause()
    {
        IsHeld = true;
    }

    public void Resume()
    {
        IsHeld = false;
    }

    public void SendSoundNumber(int soundNumber, float pan)
    {
        Sends.Add((soundNumber, pan, _tick));
    }

    public void StopAllSounds()
    {
        StopCount++;
    }

    /// <summary>How many ticks the sink has been moved on by.</summary>
    public int TickCount => _tick;

    /// <summary>The ticks the sound numbers went out on, in order.</summary>
    public List<int> SendTicks()
    {
        return [.. Sends.Select(send => send.Tick)];
    }

    /// <summary>The sound numbers sent, in order.</summary>
    public List<int> SoundNumbers()
    {
        return [.. Sends.Select(send => send.SoundNumber)];
    }

    public void Tick()
    {
        _tick++;
    }
}
