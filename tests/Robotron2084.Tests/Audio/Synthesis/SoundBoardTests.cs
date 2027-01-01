using Robotron2084.Audio;
using Robotron2084.Audio.Synthesis;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Audio.Synthesis;

/// <summary>
///     The game's sound board, rebuilt from the sound ROM's source. The expectations were measured against
///     MAME 0.288 driving the same sound tables through the arcade's own <c>SNDSEQ</c> (notes §126); the board
///     itself is checked change for change against the real ROM by the sound player's tests (notes §130).
/// </summary>
public class SoundBoardTests
{
    /// <summary>The port's fixed update rate, which the wave-clear screen is timed in.</summary>
    private const int PortTicksPerSecond = 60;

    private const int SampleRate = 44_100;

    /// <summary>Loudness below which a stretch of sound counts as silence.</summary>
    private const float Silence = 0.01f;

    /// <summary>
    ///     The eight coin sounds (<c>CNSND</c>, notes §130): each is built, is heard, and ends by itself within a few seconds
    ///     (the board has no loop in any of them, so a run that never ends would be a mistake in the port).
    /// </summary>
    [Theory]
    [InlineData(0x0C)]
    [InlineData(0x20)]
    [InlineData(0x24)]
    [InlineData(0x27)]
    [InlineData(0x2D)]
    [InlineData(0x35)]
    [InlineData(0x3A)]
    [InlineData(0x3E)]
    public void EachCoinSound_IsHeard_ThenEndsByItself(int soundNumber)
    {
        var (soundBoard, soundBoardRenderer) = StartBoard();

        soundBoard.SendSoundNumber(soundNumber);

        Assert.True(soundBoard.CanPlay(soundNumber));
        var whileItPlays = Loudness(soundBoardRenderer, 1.0);
        Loudness(soundBoardRenderer, 9.0);
        Assert.True(whileItPlays > Silence, $"Coin sound ${soundNumber:X2} was silent.");
        Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence,
            $"Coin sound ${soundNumber:X2} had not ended after ten seconds.");
    }

    /// <summary>
    ///     Every one of the board's 63 sounds (<see cref="BoardSounds" />, the sound test page's list) has a routine, and each
    ///     can be
    ///     played for three seconds without the board failing or going quiet when it should not: only the three that
    ///     are silent in the source (<c>BGEND</c>, <c>ORGANT</c>, <c>ORGANN</c>) make no sound.
    /// </summary>
    [Fact]
    public void EveryBoardSound_HasARoutine_AndIsHeardUnlessTheSourceMakesItSilent()
    {
        int[] silent = [0x13, 0x1B, 0x1C];
        foreach (var sound in BoardSounds.All)
        {
            var (soundBoard, soundBoardRenderer) = StartBoard();
            Assert.True(soundBoard.CanPlay(sound.Number), $"{sound.Name} has no routine.");

            soundBoard.SendSoundNumber(sound.Number);

            var loudness = Loudness(soundBoardRenderer, 3);
            Assert.Equal(silent.Contains(sound.Number), loudness < Silence);
        }
    }

    [Fact]
    public void EverySoundNumberTheGameSends_HasARoutine()
    {
        var soundBoard = new SoundBoard();
        var sent = SoundTables.All.SelectMany(table => table.Entries).Select(entry => (int)entry.SoundNumber);

        Assert.All(sent, soundNumber => Assert.True(soundBoard.CanPlay(soundNumber), $"sound ${soundNumber:X2}"));
    }

    /// <summary>
    ///     The volume preview (port only): the last number each of its tables sends the board is heard and ends by itself,
    ///     so changing the volume never leaves a sound playing on.
    /// </summary>
    [Fact]
    public void EveryVolumePreviewSound_IsHeard_ThenEndsByItself()
    {
        Assert.All(SoundTables.VolumePreview, table =>
        {
            var (soundBoard, soundBoardRenderer) = StartBoard();
            int soundNumber = table.Entries[^1].SoundNumber;

            soundBoard.SendSoundNumber(soundNumber);

            var whileItPlays = Loudness(soundBoardRenderer, 1.0);
            Loudness(soundBoardRenderer, 9.0);
            Assert.True(whileItPlays > Silence, $"Sound ${soundNumber:X2} was silent.");
            Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence, $"Sound ${soundNumber:X2} had not ended.");
        });
    }

    [Fact]
    public void SoundNumber0_IsNotASound_AndIsIgnored()
    {
        var (soundBoard, soundBoardRenderer) = StartBoard();

        soundBoard.SendSoundNumber(0);

        Assert.False(soundBoard.CanPlay(0));
        Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence);
    }

    [Fact]
    public void SoundNumber13_StopsWhateverIsPlaying()
    {
        // The shell bounce table ends with it for one vblank (R5 $4B16: (1,4,$14) (1,1,$13)).
        var (soundBoard, soundBoardRenderer) = StartBoard();
        soundBoard.SendSoundNumber(0x04);
        Loudness(soundBoardRenderer, 0.5);

        soundBoard.SendSoundNumber(0x13);
        Loudness(soundBoardRenderer, 0.25);

        Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence);
    }

    [Fact]
    public void Stop_ClearsTheCurrentSoundAndReturnsTheBoardToSilence()
    {
        var soundBoard = new SoundBoard();
        soundBoard.SendSoundNumber(0x04);
        soundBoard.Run(1);

        soundBoard.Stop();

        Assert.False(soundBoard.IsPlaying());
        Assert.Equal((byte)0, soundBoard.OutputLevel);
    }

    [Fact]
    public void TheBoardIsSilent_UntilItIsSentASoundNumber()
    {
        var (_, soundBoardRenderer) = StartBoard();

        Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence);
    }

    /// <summary>
    ///     The wave-end music is a sound the BOARD loops: it keeps playing after the ROM's table has asked for
    ///     it for the last time, so the next wave's own sounds could cut it short wherever the loop had got
    ///     to. Measure the phrase here, then pin the held voice between the table's last ask and the music's own
    ///     end — the exact value inside that window is set by ear (notes §128).
    /// </summary>
    [Fact]
    public void TheHeldVoiceStaysWithinTheWaveEndMusic()
    {
        var soundBoard = new SoundBoard();
        var soundBoardRenderer = new SoundBoardRenderer(soundBoard, SampleRate);
        soundBoard.SendSoundNumber(0x0E);

        const int measuredTicks = 1800;
        var level = new float[measuredTicks + 1];
        for (var tick = 1; tick <= measuredTicks; tick++)
            level[tick] = Loudness(soundBoardRenderer, 1 / (double)PortTicksPerSecond);

        var period = Enumerable.Range(60, 341).MinBy(candidate => GetAverageDifference(level, candidate));
        Assert.InRange(period, 175, 191); // 183 ticks = 3.05 s

        // The ROM's table asks for the sound 29 times, 4 ticks apart, the first at tick 1, so the last
        // ask lands at tableEndsAt and the phrase that follows it plays out to musicEndsAt. The hold sits
        // between them: long enough that every ask is heard, short enough never to outlast the music.
        var line = SoundTables.WaveEnd.Entries[0];
        var tableEndsAt = 1 + (line.Repetitions - 1) * line.LengthVblanks;
        var musicEndsAt = tableEndsAt + period;

        Assert.InRange(SoundTuning.WaveEndMusicTicks, tableEndsAt, musicEndsAt);
    }

    [Fact]
    public void TheLaser_IsHeard_ThenDiesAwayWithinThreeSeconds()
    {
        var (soundBoard, soundBoardRenderer) = StartBoard();

        soundBoard.SendSoundNumber(0x25);

        Assert.True(Loudness(soundBoardRenderer, 0.25) > 0.3f);
        Loudness(soundBoardRenderer, 2.75);
        Assert.True(Loudness(soundBoardRenderer, 0.5) < Silence);
    }

    [Fact]
    public void TheShellFireSound_KeepsGoing_UntilSomethingReplacesIt()
    {
        var (soundBoard, soundBoardRenderer) = StartBoard();

        soundBoard.SendSoundNumber(0x04);
        Loudness(soundBoardRenderer, 5);

        Assert.True(Loudness(soundBoardRenderer, 0.5) > 0.3f);
    }

    /// <summary>Gets how far the loudness is, on average, from what it is a number of ticks later. The first tick is at index 1.</summary>
    private static double GetAverageDifference(float[] level, int ticksLater)
    {
        double difference = 0;
        for (var tick = 1; tick + ticksLater < level.Length; tick++)
            difference += Math.Abs(level[tick] - level[tick + ticksLater]);

        return difference / (level.Length - 1 - ticksLater);
    }

    private static float Loudness(SoundBoardRenderer soundBoardRenderer, double seconds)
    {
        var samples = new float[(int)(SampleRate * seconds)];
        soundBoardRenderer.Render(samples);
        var sumOfSquares = samples.Sum(sample => (double)sample * sample);
        return (float)Math.Sqrt(sumOfSquares / samples.Length);
    }

    private static (SoundBoard SoundBoard, SoundBoardRenderer SoundBoardRenderer) StartBoard()
    {
        var soundBoard = new SoundBoard();
        return (soundBoard, new SoundBoardRenderer(soundBoard, SampleRate));
    }
}
