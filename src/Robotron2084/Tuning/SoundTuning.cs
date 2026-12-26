namespace Robotron2084.Tuning;

/// <summary>
///     How the sound board is played through the computer's speakers: the port's own settings, plus the one property
///     of the board's ROM that has to be measured.
/// </summary>
public static class SoundTuning
{
    /// <summary>
    ///     The loudest a Berzerk word's sample can be and still count as the silence around the word, from 0 to 32767.
    /// </summary>
    /// <remarks>
    ///     Port only. Every word sample has about 60 milliseconds of silence before the word and 70 to 105 after it, so two
    ///     words played one after the other had a gap of about 150 milliseconds. That silence is exact zeros, so a low level
    ///     cuts it without touching the word.
    /// </remarks>
    public const int BerzerkWordSilenceLevel = 64;

    /// <summary>How much of the silence is kept at each end of a Berzerk word, in milliseconds.</summary>
    /// <remarks>Port only. A few milliseconds, so each word still starts and stops on silence.</remarks>
    public const int BerzerkWordSilenceMarginMilliseconds = 5;

    /// <summary>
    ///     How far the sound board's share of its volume moves in one tick, when the speech starts or stops talking.
    /// </summary>
    /// <remarks>Port only. The whole change, from 1 to <see cref="BoardVolumeWhileSpeaking" />, takes four ticks.</remarks>
    public const float BoardVolumeStepPerTick = 0.15f;

    /// <summary>
    ///     The share of <see cref="BoardVolume" /> the sound board plays at while the speech is talking, from 0 (silent)
    ///     to 1 (no quieter).
    /// </summary>
    /// <remarks>
    ///     Port only. Measured: the player's laser is about 0.35 loud (the square root of the mean of the squared samples)
    ///     at <see cref="BoardVolume" />, and the Berzerk words about 0.17 at a <see cref="SpeechVolume" /> of 1. At this
    ///     share the laser drops to about 0.07, well below the words. It was 0.4, which left the laser at about 0.14,
    ///     close enough to the words that they could hardly be heard over the game.
    /// </remarks>
    public const float BoardVolumeWhileSpeaking = 0.2f;

    /// <summary>
    ///     How loud the sound board plays with GAME EFFECTS VOLUME and MASTER VOLUME at full, from 0 (silent) to 1 (as loud as the output
    ///     allows).
    /// </summary>
    public const float BoardVolume = 0.5f;

    /// <summary>
    ///     How many times louder than it was recorded the general speech is made as it is loaded. Its loudest parts are
    ///     softened so that they still fit (<see cref="Robotron2084.Audio.Models.PcmSound.GetAmplified" />).
    /// </summary>
    /// <remarks>
    ///     Port only. The general speech is to be louder than the Berzerk speech at the same volume setting. Measured (the
    ///     mean of the squared samples, in decibels below full scale): "DENIED" is at 17.6 as recorded and 10 at this gain.
    ///     The Berzerk words are at 15.1 on average, and the loudest is at 12.4.
    /// </remarks>
    public const float GeneralSpeechGain = 2.5f;

    /// <summary>
    ///     How loud the speech plays with its volume setting and MASTER VOLUME at full, from 0 (silent) to 1 (as loud as the output allows).
    ///     It is separate from the sound board's volume.
    /// </summary>
    /// <remarks>
    ///     Port only. As loud as it can be: even so, the speech is quieter than the board's loudest sounds at
    ///     <see cref="BoardVolume" />.
    /// </remarks>
    public const float SpeechVolume = 1f;

    /// <summary>
    ///     How far towards one speaker a sound from the playfield's edge is placed: 0 keeps every sound in the
    ///     middle, 1 puts a sound from the very edge wholly in one speaker.
    /// </summary>
    public const float StereoWidth = 0.8f;

    /// <summary>
    ///     How long the voice is held for the wave-end music, in
    ///     <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">port ticks</see> from the moment the music is asked for.
    /// </summary>
    /// <remarks>
    ///     Notes §128. The board loops sound <c>$0E</c>. Its phrase lasts 183 ticks, and the ROM's table asks for it 29
    ///     times, 4 ticks apart, so the last ask lands on tick 113 and the phrase that follows it plays out to about tick
    ///     296. Tick 113 is the shortest a hold can usefully be and the play-out is the longest. The value is tuned by ear
    ///     and sits a little under the full play-out, which was too long.
    /// </remarks>
    public const int WaveEndMusicTicks = 236;
}
