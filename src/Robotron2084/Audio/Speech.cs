using Robotron2084.Audio.Models;

namespace Robotron2084.Audio;

/// <summary>
///     The game's speech service: set up once when the game loads, moved on once a port tick, and asked for lines from
///     anywhere in the game.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no speech sound chip, so this is not in the arcade game.</item>
///         <item>
///             The general speech (<see cref="SayGeneral" />) has a voice to itself, so it is heard at once and does not
///             hold up what the robots are saying.
///         </item>
///         <item>
///             It is separate from <see cref="Sound" />. Speech is never cut off by a sound effect, and a line is never
///             cut off by the next line. Sound effects cut each other off, as on the arcade's sound board.
///         </item>
///         <item>
///             Until <see cref="Initialise" /> runs (in the tests, or when the computer has no sound output), asking for
///             a line does nothing.
///         </item>
///     </list>
/// </remarks>
public static class Speech
{
    private static SpeechChannel? _generalSpeechChannel;
    private static ISpeechVoice? _generalSpeechVoice;
    private static bool _isPaused;
    private static SpeechChannel? _speechChannel;
    private static ISpeechVoice? _speechVoice;

    /// <summary>
    ///     Set by the app shell every tick, with <see cref="Sound.AttractMuted" />: true while the attract sequence is on
    ///     screen and the ATTRACT MODE SOUND setting is off. While it is set, asking for a line does nothing, and no line
    ///     already waiting is started. A real game keeps its speech.
    /// </summary>
    public static bool AttractMuted { get; set; }

    /// <summary>Sets up the speech service with the voices that will speak the lines.</summary>
    /// <param name="speechVoice">The robots' voice.</param>
    /// <param name="generalSpeechVoice">The voice of the general speech, or null for none.</param>
    public static void Initialise(ISpeechVoice speechVoice, ISpeechVoice? generalSpeechVoice = null)
    {
        Shutdown();
        _speechVoice = speechVoice;
        _speechChannel = new SpeechChannel(speechVoice);
        _generalSpeechVoice = generalSpeechVoice;
        if (generalSpeechVoice is not null)
            _generalSpeechChannel = new SpeechChannel(generalSpeechVoice);
    }

    /// <summary>Gets whether a line is being spoken or waiting to be spoken.</summary>
    public static bool IsBusy()
    {
        return _speechChannel?.IsBusy() == true || _generalSpeechChannel?.IsBusy() == true;
    }

    /// <summary>Asks for a line to be spoken after any lines already waiting.</summary>
    /// <param name="lineName">The name of the line: the WAV file's name without the extension.</param>
    public static void Say(string lineName)
    {
        if (AttractMuted)
            return;

        _speechChannel?.Say(lineName);
    }

    /// <summary>
    ///     Asks for the Berzerk robot to say words, one after another, at the pitch and volume its samples were recorded at
    ///     (<see cref="BerzerkVoiceSetting.Sample" />), after anything already waiting.
    /// </summary>
    /// <param name="berzerkWords">The words, in order, such as The, Humanoid, Must, Not, Escape. A Pause is a short silence.</param>
    public static void SayBerzerk(params BerzerkWord[] berzerkWords)
    {
        SayBerzerk(BerzerkVoiceSetting.Sample, berzerkWords);
    }

    /// <summary>
    ///     Asks for the Berzerk robot to say words, one after another, at one of its pitches and volumes, after anything
    ///     already waiting.
    /// </summary>
    /// <param name="berzerkVoiceSetting">
    ///     The pitch, where higher is higher and quicker, and the volume, each from 0 to 7.
    /// </param>
    /// <param name="berzerkWords">The words, in order, such as The, Humanoid, Must, Not, Escape. A Pause is a short silence.</param>
    /// <exception cref="ArgumentOutOfRangeException">The pitch or the volume is not from 0 to 7.</exception>
    public static void SayBerzerk(BerzerkVoiceSetting berzerkVoiceSetting, params BerzerkWord[] berzerkWords)
    {
        SayBerzerk(berzerkVoiceSetting, SpeechPriority.Normal, berzerkWords);
    }

    /// <summary>
    ///     Asks for the Berzerk robot to say words, one after another, at one of its pitches and volumes. They wait behind
    ///     anything already waiting, unless they matter more than what is being said: then that is stopped and dropped.
    /// </summary>
    /// <param name="berzerkVoiceSetting">The pitch, where higher is higher and quicker, and the volume, each from 0 to 7.</param>
    /// <param name="speechPriority">How much the words matter.</param>
    /// <param name="berzerkWords">The words, in order. A Pause is a short silence.</param>
    /// <exception cref="ArgumentOutOfRangeException">The pitch or the volume is not from 0 to 7.</exception>
    public static void SayBerzerk(BerzerkVoiceSetting berzerkVoiceSetting, SpeechPriority speechPriority, params BerzerkWord[] berzerkWords)
    {
        var pitchOctaves = BerzerkVoice.GetPitchOctaves(berzerkVoiceSetting.Pitch);
        var volumeShare = BerzerkVoice.GetVolumeShare(berzerkVoiceSetting.Volume);
        if (AttractMuted || _speechChannel is not { } speechChannel)
            return;

        foreach (var berzerkWord in berzerkWords)
        {
            if (berzerkWord == BerzerkWord.Pause)
            {
                speechChannel.Wait(BerzerkVoice.PauseTicks, speechPriority);
                continue;
            }

            speechChannel.Say(BerzerkVoice.GetLineName(berzerkWord), pitchOctaves, volumeShare, speechPriority);
        }
    }

    /// <summary>
    ///     Asks for a line of the general speech, the game's own. It is said at once, whatever the robots are saying. Nothing
    ///     is said if the game is still saying its last line.
    /// </summary>
    /// <param name="generalLine">The line.</param>
    public static void SayGeneral(GeneralLine generalLine)
    {
        if (AttractMuted || _generalSpeechChannel is not { } generalSpeechChannel || generalSpeechChannel.IsBusy())
            return;

        generalSpeechChannel.Say(generalLine.ToString().ToUpperInvariant());
    }

    /// <summary>Asks for Gorf to say a line, raised or lowered if asked, after anything already waiting.</summary>
    /// <param name="gorfLine">The line.</param>
    /// <param name="pitchOctaves">
    ///     How far to raise (more than 0) or lower (less than 0) the line, in octaves, up to
    ///     <see cref="GorfVoice.MaximumPitchOctaves" /> either way. 0, unless given, says it as recorded. Raised, it is
    ///     also quicker; lowered, slower.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">The pitch is more than an octave either way.</exception>
    public static void SayGorf(GorfLine gorfLine, float pitchOctaves = 0f)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pitchOctaves, -GorfVoice.MaximumPitchOctaves);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pitchOctaves, GorfVoice.MaximumPitchOctaves);
        if (AttractMuted)
            return;

        _speechChannel?.Say(GorfVoice.GetLineName(gorfLine), pitchOctaves);
    }

    /// <summary>
    ///     Holds the speech where it is while the game is paused, even in the middle of a word, and carries on from there
    ///     afterwards.
    /// </summary>
    /// <param name="isPaused">True while the game is paused. The app shell says so every tick.</param>
    public static void SetPaused(bool isPaused)
    {
        if (isPaused == _isPaused)
            return;

        _isPaused = isPaused;
        if (isPaused)
        {
            _speechVoice?.Pause();
            _generalSpeechVoice?.Pause();
            return;
        }

        _speechVoice?.Resume();
        _generalSpeechVoice?.Resume();
    }

    /// <summary>Stops all speech and drops anything waiting to be spoken.</summary>
    public static void Stop()
    {
        _speechChannel?.Stop();
        _generalSpeechChannel?.Stop();
    }

    /// <summary>
    ///     Switches the speech service off and frees what the voices hold, if they hold anything that needs freeing. Asking
    ///     for a line afterwards does nothing, until <see cref="Initialise" /> runs again.
    /// </summary>
    public static void Shutdown()
    {
        (_speechVoice as IDisposable)?.Dispose();
        (_generalSpeechVoice as IDisposable)?.Dispose();
        _speechVoice = null;
        _speechChannel = null;
        _generalSpeechVoice = null;
        _generalSpeechChannel = null;
        _isPaused = false;
    }

    /// <summary>
    ///     Moves the speech on by one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, unless it is
    ///     paused (<see cref="SetPaused" />).
    /// </summary>
    public static void Tick()
    {
        if (AttractMuted || _isPaused)
            return;

        _speechChannel?.Tick();
        _generalSpeechChannel?.Tick();
    }

    /// <summary>Puts the speech service back as it is before <see cref="Initialise" />: no voice, and nothing muted (test hook).</summary>
    internal static void ResetForTesting()
    {
        Shutdown();
        AttractMuted = false;
    }
}
