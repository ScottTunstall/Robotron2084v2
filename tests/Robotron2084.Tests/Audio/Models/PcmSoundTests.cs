using Microsoft.Xna.Framework.Audio;
using Robotron2084.Audio.Models;
using Xunit;

namespace Robotron2084.Tests.Audio.Models;

/// <summary>Cutting the silence off the start and end of a sound.</summary>
public sealed class PcmSoundTests
{
    /// <summary>A sample rate where one millisecond is one sample, to keep the numbers small.</summary>
    private const int OneSamplePerMillisecond = 1000;

    [Fact]
    public void ASampleAtTheSilenceLevelIsSilence()
    {
        var trimmed = CreateMono(64, -64, 65, 64).GetTrimmed(64, 0);

        Assert.Equal([65], ToSamples(trimmed.Samples));
    }

    [Fact]
    public void ASoundThatIsAllSilenceIsKeptAsItIs()
    {
        var pcmSound = CreateMono(0, 10, 0);

        Assert.Same(pcmSound, pcmSound.GetTrimmed(64, 0));
    }

    [Fact]
    public void AStereoFrameIsLoudWhenEitherChannelIsLoud()
    {
        // Left, right, left, right ...: only the right channel of the second frame is loud.
        PcmSound pcmSound = new(ToBytes([0, 0, 0, 500, 0, 0]), OneSamplePerMillisecond, AudioChannels.Stereo);

        var trimmed = pcmSound.GetTrimmed(64, 0);

        Assert.Equal([0, 500], ToSamples(trimmed.Samples));
        Assert.Equal(AudioChannels.Stereo, trimmed.Channels);
    }

    [Fact]
    public void CutsTheSilenceAtBothEnds()
    {
        var trimmed = CreateMono(0, 0, 0, 500, -700, 300, 0, 0).GetTrimmed(64, 0);

        Assert.Equal([500, -700, 300], ToSamples(trimmed.Samples));
    }

    [Fact]
    public void KeepsQuietSamplesInsideTheSound()
    {
        var trimmed = CreateMono(0, 500, 0, 0, 10, 0, 500, 0).GetTrimmed(64, 0);

        Assert.Equal([500, 0, 0, 10, 0, 500], ToSamples(trimmed.Samples));
    }

    [Fact]
    public void KeepsTheMarginOfSilenceAtEachEnd()
    {
        var trimmed = CreateMono(0, 0, 0, 0, 500, 0, 0, 0, 0).GetTrimmed(64, 2);

        Assert.Equal([0, 0, 500, 0, 0], ToSamples(trimmed.Samples));
    }

    [Fact]
    public void KeepsTheSampleRate()
    {
        Assert.Equal(OneSamplePerMillisecond, CreateMono(0, 500, 0).GetTrimmed(64, 0).SampleRate);
    }

    [Fact]
    public void RejectsANegativeSilenceLevelOrMargin()
    {
        var pcmSound = CreateMono(500);

        Assert.Equal("silenceLevel", Assert.Throws<ArgumentOutOfRangeException>(() => pcmSound.GetTrimmed(-1, 0)).ParamName);
        Assert.Equal("marginMilliseconds", Assert.Throws<ArgumentOutOfRangeException>(() => pcmSound.GetTrimmed(0, -1)).ParamName);
    }

    [Fact]
    public void Amplified_AQuietSoundIsThatManyTimesLouder()
    {
        var amplified = CreateMono(0, 1000, -2000).GetAmplified(2.5f);

        Assert.Equal([0, 2500, -5000], ToSamples(amplified.Samples));
    }

    [Fact]
    public void Amplified_ALoudSoundStaysInRange_AndKeepsItsOrder()
    {
        var samples = ToSamples(CreateMono(10000, 15000, 20000, -20000).GetAmplified(2.5f).Samples);

        Assert.True(samples[0] < samples[1] && samples[1] < samples[2]);
        Assert.InRange(samples[2], 20000, short.MaxValue);
        Assert.Equal(-samples[2], samples[3]);
        Assert.InRange(CreateAmplifiedLoudest(), short.MaxValue / 2, short.MaxValue);
    }

    [Fact]
    public void Amplified_RejectsAGainThatWouldMakeItQuieter()
    {
        Assert.Equal("gain", Assert.Throws<ArgumentOutOfRangeException>(() => CreateMono(500).GetAmplified(0.5f)).ParamName);
    }

    [Theory]
    [InlineData(3, AudioChannels.Mono)]
    [InlineData(2, AudioChannels.Stereo)]
    public void RejectsSamplesThatDoNotFillWholeFrames(int byteCount, AudioChannels channels)
    {
        var exception = Assert.Throws<ArgumentException>(() => new PcmSound(new byte[byteCount], OneSamplePerMillisecond, channels));

        Assert.Equal("Samples", exception.ParamName);
    }

    [Theory]
    [InlineData(0, AudioChannels.Mono, "SampleRate")]
    [InlineData(-1, AudioChannels.Mono, "SampleRate")]
    [InlineData(1000, (AudioChannels)0, "Channels")]
    [InlineData(1000, (AudioChannels)3, "Channels")]
    public void RejectsASampleRateOrChannelCountItCannotHave(int sampleRate, AudioChannels channels, string parameterName)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PcmSound([], sampleRate, channels));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void TheMarginStopsAtTheSoundsOwnEnds()
    {
        var trimmed = CreateMono(0, 500, 0).GetTrimmed(64, 10);

        Assert.Equal([0, 500, 0], ToSamples(trimmed.Samples));
    }

    private static int CreateAmplifiedLoudest()
    {
        return Math.Abs((int)ToSamples(CreateMono(short.MinValue).GetAmplified(10f).Samples)[0]);
    }

    private static PcmSound CreateMono(params short[] samples)
    {
        return new PcmSound(ToBytes(samples), OneSamplePerMillisecond, AudioChannels.Mono);
    }

    private static byte[] ToBytes(short[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static short[] ToSamples(byte[] bytes)
    {
        var samples = new short[bytes.Length / 2];
        Buffer.BlockCopy(bytes, 0, samples, 0, bytes.Length);
        return samples;
    }
}
