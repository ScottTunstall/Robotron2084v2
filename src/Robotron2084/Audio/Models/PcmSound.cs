using System.Buffers.Binary;
using Microsoft.Xna.Framework.Audio;

namespace Robotron2084.Audio.Models;

/// <summary>A sound as 16-bit samples, ready to be made into a <see cref="SoundEffect" />.</summary>
/// <param name="Samples">The samples, two bytes each, low byte first. With two channels, left and right take turns.</param>
/// <param name="SampleRate">How many samples a second each channel plays.</param>
/// <param name="Channels">One channel or two.</param>
/// <exception cref="ArgumentOutOfRangeException">
///     <paramref name="SampleRate" /> is not above 0, or <paramref name="Channels" /> is not one or two.
/// </exception>
/// <exception cref="ArgumentException"><paramref name="Samples" /> does not fill whole frames: a sample for each channel.</exception>
public sealed record PcmSound(byte[] Samples, int SampleRate, AudioChannels Channels)
{
    /// <summary>The bytes in one sample.</summary>
    private const int BytesPerSample = 2;

    /// <summary>The milliseconds in a second.</summary>
    private const int MillisecondsPerSecond = 1000;

    /// <summary>The share of the loudest a sample can be, above which <see cref="GetAmplified" /> raises it by less and less.</summary>
    private const float SofteningLevel = 0.6f;

    /// <summary>The samples, two bytes each, low byte first.</summary>
    public byte[] Samples { get; } = RequireWholeFrames(Samples, Channels);

    /// <summary>How many samples a second each channel plays.</summary>
    public int SampleRate { get; } = RequirePositive(SampleRate);

    /// <summary>One channel or two.</summary>
    public AudioChannels Channels { get; } = RequireDefined(Channels);

    /// <summary>
    ///     Gets the sound made louder. A sample that would come out louder than <see cref="SofteningLevel" /> is raised by less
    ///     and less, so that it never goes past the loudest a sample can be, which would crackle.
    /// </summary>
    /// <param name="gain">How many times louder, 1 or more.</param>
    /// <returns>The louder sound.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gain" /> is less than 1.</exception>
    public PcmSound GetAmplified(float gain)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(gain, 1f);

        var amplifiedSamples = new byte[Samples.Length];
        for (var offset = 0; offset + BytesPerSample <= Samples.Length; offset += BytesPerSample)
        {
            var sample = BinaryPrimitives.ReadInt16LittleEndian(Samples.AsSpan(offset));
            var level = MathF.Abs(sample * gain) / short.MaxValue;
            if (level > SofteningLevel)
                level = SofteningLevel + ((1f - SofteningLevel) * MathF.Tanh((level - SofteningLevel) / (1f - SofteningLevel)));
            var amplified = (short)MathF.Round(MathF.Sign(sample) * level * short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(amplifiedSamples.AsSpan(offset), amplified);
        }

        return new PcmSound(amplifiedSamples, SampleRate, Channels);
    }

    /// <summary>
    ///     Gets the sound with the silence at its start and end cut off. A little of the silence is kept at each end, so
    ///     the sound still starts and stops on quiet samples.
    /// </summary>
    /// <param name="silenceLevel">The loudest a sample can be and still count as silence, from 0 to 32767.</param>
    /// <param name="marginMilliseconds">How much of the silence is kept at each end, in milliseconds.</param>
    /// <returns>The shorter sound, or this sound when it is all silence.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="silenceLevel" /> is not from 0 to 32767, or <paramref name="marginMilliseconds" /> is less than 0.
    /// </exception>
    public PcmSound GetTrimmed(int silenceLevel, int marginMilliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(silenceLevel);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(silenceLevel, short.MaxValue);
        ArgumentOutOfRangeException.ThrowIfNegative(marginMilliseconds);

        var bytesPerFrame = BytesPerSample * (int)Channels;
        var frameCount = Samples.Length / bytesPerFrame;
        if (GetLoudFrames(frameCount, bytesPerFrame, silenceLevel) is not var (firstLoudFrame, lastLoudFrame))
            return this;

        var marginFrames = (int)Math.Min(int.MaxValue, (long)SampleRate * marginMilliseconds / MillisecondsPerSecond);
        var startFrame = (int)Math.Max(0L, firstLoudFrame - (long)marginFrames);
        var endFrame = (int)Math.Min(frameCount, lastLoudFrame + 1L + marginFrames);
        var trimmedSamples = Samples.AsSpan(startFrame * bytesPerFrame, (endFrame - startFrame) * bytesPerFrame).ToArray();
        return new PcmSound(trimmedSamples, SampleRate, Channels);
    }

    private static byte[] RequireWholeFrames(byte[] samples, AudioChannels channels)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var bytesPerFrame = BytesPerSample * (int)RequireDefined(channels);
        if (samples.Length % bytesPerFrame != 0)
            throw new ArgumentException("The samples do not fill whole frames.", nameof(samples));

        return samples;
    }

    private static int RequirePositive(int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        return sampleRate;
    }

    private static AudioChannels RequireDefined(AudioChannels channels)
    {
        if (!Enum.IsDefined(channels))
            throw new ArgumentOutOfRangeException(nameof(channels), channels, "A sound has one channel or two.");

        return channels;
    }

    /// <summary>Gets the first and the last frame that are louder than silence.</summary>
    /// <param name="frameCount">How many frames the sound has.</param>
    /// <param name="bytesPerFrame">The bytes in one frame.</param>
    /// <param name="silenceLevel">The loudest a sample can be and still count as silence.</param>
    /// <returns>The two frames, or null when the whole sound is silent.</returns>
    private (int First, int Last)? GetLoudFrames(int frameCount, int bytesPerFrame, int silenceLevel)
    {
        (int First, int Last)? loudFrames = null;
        for (var frame = 0; frame < frameCount; frame++)
        {
            if (IsLoud(frame, bytesPerFrame, silenceLevel))
                loudFrames = (loudFrames?.First ?? frame, frame);
        }

        return loudFrames;
    }

    /// <summary>Says whether any channel of one frame is louder than silence.</summary>
    /// <param name="frame">The frame: one sample for each channel.</param>
    /// <param name="bytesPerFrame">The bytes in one frame.</param>
    /// <param name="silenceLevel">The loudest a sample can be and still count as silence.</param>
    /// <returns>True when a sample in the frame is louder than <paramref name="silenceLevel" />.</returns>
    private bool IsLoud(int frame, int bytesPerFrame, int silenceLevel)
    {
        for (var offset = 0; offset < bytesPerFrame; offset += BytesPerSample)
        {
            var sample = BinaryPrimitives.ReadInt16LittleEndian(Samples.AsSpan((frame * bytesPerFrame) + offset, BytesPerSample));
            if (Math.Abs((int)sample) > silenceLevel)
                return true;
        }

        return false;
    }
}
