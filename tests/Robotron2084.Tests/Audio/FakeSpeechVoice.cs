using Robotron2084.Audio;
using Xunit;

namespace Robotron2084.Tests.Audio;

/// <summary>A voice that speaks each line for a set number of ticks, and records what it was asked to speak.</summary>
internal sealed class FakeSpeechVoice : ISpeechVoice
{
    private int _ticksLeft;

    /// <summary>True from <see cref="Pause" /> until <see cref="Resume" />.</summary>
    public bool IsHeld { get; private set; }

    /// <summary>The lines it was asked to speak, in order.</summary>
    public List<string> SpokenLineNames { get; } = [];

    /// <summary>How far each spoken line was raised or lowered, in octaves, in the order spoken.</summary>
    public List<float> SpokenPitchOctaves { get; } = [];

    /// <summary>How loud each spoken line was, as a share of the speech's volume, in the order spoken.</summary>
    public List<float> SpokenVolumeShares { get; } = [];

    /// <summary>How many ticks each line takes to speak.</summary>
    public int TicksPerLine { get; init; } = 3;

    /// <summary>
    ///     Whether the voice falls silent the moment it is told to stop. When false, a line it is speaking goes on until the
    ///     voice's next tick, as a real voice's stop may land a little late.
    /// </summary>
    public bool StopsAtOnce { get; init; } = true;

    /// <summary>How many times the voice was told to stop.</summary>
    public int StopCount { get; private set; }

    /// <inheritdoc />
    public bool IsSpeaking()
    {
        return _ticksLeft > 0;
    }

    /// <inheritdoc />
    public void Pause()
    {
        IsHeld = true;
    }

    /// <inheritdoc />
    public void Resume()
    {
        IsHeld = false;
    }

    /// <inheritdoc />
    public void Speak(string lineName, float pitchOctaves, float volumeShare)
    {
        Assert.Equal(0, _ticksLeft); // the channel must never start a line over a line being spoken
        SpokenLineNames.Add(lineName);
        SpokenPitchOctaves.Add(pitchOctaves);
        SpokenVolumeShares.Add(volumeShare);
        _ticksLeft = TicksPerLine;
    }

    /// <inheritdoc />
    public void Stop()
    {
        StopCount++;
        if (StopsAtOnce || _ticksLeft == 0)
        {
            _ticksLeft = 0;
            return;
        }

        _ticksLeft = 1;
    }

    /// <summary>Lets one tick of the line pass, unless the voice is held.</summary>
    public void Tick()
    {
        if (!IsHeld && _ticksLeft > 0)
            _ticksLeft--;
    }
}
