using Microsoft.Xna.Framework.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Audio;

/// <summary>
///     The game's one sound service. Like the arcade, which has one sound board playing one sound at a
///     time, the port has one <see cref="SoundEngine" />: set up once when the game loads, moved on once a
///     port tick, and asked for sounds from anywhere in the game.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRS22.ASM</c>, routine <c>SNDLDV</c> (reached through the <c>SNDLD</c>
///             jump vector in <c>RRF.ASM</c>).
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$D3C7</c>.</item>
///     </list>
///     Until <see cref="Initialise" /> runs (in the tests, or when the computer has no sound output), asking
///     for a sound does nothing.
/// </remarks>
public static class Sound
{
    private static IAudioSink? _audioSink;
    private static SoundEffectInstance? _familyChaseMusic;
    private static TimeSpan? _familyChaseMusicDuration;
    private static bool _isPaused;
    private static SoundEngine? _soundEngine;
    private static TransporterSound _transporterSound = new();

    /// <summary>
    ///     Set by the app shell every tick (notes §131): true while the attract sequence is on screen and
    ///     the operator's ATTRACT MODE SOUND setting is off. While it is set, asking for a sound does
    ///     nothing — a real game keeps its sound.
    /// </summary>
    public static bool AttractMuted { get; set; }

    /// <summary>
    ///     The master switch. Sound is on whenever the game runs; the tests, which share this one static
    ///     service process-wide, turn it off. While it is off, asking for a sound does nothing.
    /// </summary>
    public static bool Enabled { get; set; } = true;

    /// <summary>The family chase music's duration, or null when it is unavailable.</summary>
    public static TimeSpan? FamilyChaseMusicDuration => _familyChaseMusicDuration;

    /// <summary>Holds every board sound where it is while the game is paused, and carries on from there afterwards. Port only.</summary>
    /// <param name="isPaused">True while the game is paused. The app shell says so every tick.</param>
    /// <remarks>
    ///     Some of the board's sounds play until another number arrives. While the game is paused none does, so if the board
    ///     were left running such a sound would go on for as long as the pause.
    /// </remarks>
    public static void SetPaused(bool isPaused)
    {
        if (isPaused == _isPaused)
            return;

        _isPaused = isPaused;
        if (isPaused)
            _soundEngine?.Pause();
        else
            _soundEngine?.Resume();
    }

    /// <summary>Sets how loud the family chase music plays. Until the music is set up, this does nothing.</summary>
    /// <param name="volumeShare">The share of full volume, from 0 (silent) to 1.</param>
    public static void SetFamilyChaseMusicVolume(float volumeShare)
    {
        if (_familyChaseMusic is { } familyChaseMusic)
            familyChaseMusic.Volume = volumeShare;
    }

    /// <summary>Sets up the sound service with the sink that will play the sound numbers.</summary>
    /// <param name="audioSink">Where the sound numbers go.</param>
    public static void Initialise(IAudioSink audioSink)
    {
        Shutdown();
        _audioSink = audioSink;
        _soundEngine = new SoundEngine(audioSink);
        _transporterSound = new TransporterSound();
    }

    /// <summary>Sets the music the Extended-mode interlude plays once.</summary>
    /// <param name="soundEffect">The family chase music loaded from the content pipeline.</param>
    public static void InitialiseFamilyChaseMusic(SoundEffect soundEffect)
    {
        _familyChaseMusic?.Dispose();
        _familyChaseMusic = soundEffect.CreateInstance();
        _familyChaseMusic.IsLooped = false;
        _familyChaseMusicDuration = soundEffect.Duration;
    }

    /// <summary>Starts the family chase music if sound is enabled.</summary>
    public static void PlayFamilyChaseMusic()
    {
        if (!Enabled || AttractMuted)
            return;

        _familyChaseMusic?.Play();
    }

    /// <summary>Stops the family chase music.</summary>
    public static void StopFamilyChaseMusic()
    {
        _familyChaseMusic?.Stop();
    }

    /// <summary>Stops Robotron board sounds, including wave-end music and the transporter.</summary>
    public static void StopRobotronSounds()
    {
        _soundEngine?.Stop();
        _transporterSound.Stop();
    }

    /// <summary>True while the last sound sent is still playing (see <see cref="IAudioSink.IsPlaying" />).</summary>
    public static bool IsPlaying()
    {
        return _soundEngine?.IsBoardPlaying() ?? false;
    }

    /// <summary>True while the transporter is still sending its sound to the board.</summary>
    /// <returns>True from <see cref="PlayTransporter" /> until its last send, or until <see cref="StopTransporter" />.</returns>
    public static bool IsTransporterRunning()
    {
        return _transporterSound.IsRunning();
    }

    /// <summary>
    ///     True while the wave-end music is still playing: from <see cref="PlayWaveEnd" /> until it has played out, which is
    ///     into the start of the next wave, or until a more important sound cuts it off.
    /// </summary>
    public static bool IsWaveEndMusicPlaying()
    {
        return _soundEngine?.IsVoiceHeld() ?? false;
    }

    /// <summary>Asks for a sound that is heard in the middle, between both speakers.</summary>
    /// <param name="sequence">The sound's table.</param>
    public static void Play(SoundSequence sequence)
    {
        Play(sequence, 0f);
    }

    /// <summary>Asks for a sound that is heard from a place between the speakers.</summary>
    /// <param name="sequence">The sound's table.</param>
    /// <param name="pan">Where the sound is heard: -1 is wholly left, 0 the middle, 1 wholly right.</param>
    public static void Play(SoundSequence sequence, float pan)
    {
        if (!Enabled || AttractMuted)
            return;

        _soundEngine?.Play(sequence, pan);
    }

    /// <summary>
    ///     Plays a coin sound: one of the eight <see cref="SoundTables.Coin" /> tables, chosen at random, as the original
    ///     does when a coin goes in.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRS22.ASM</c>, the coin process <c>CN1</c> (<c>LDA #5</c>, <c>LDB SEED</c>,
    ///             <c>ANDB #7</c>, <c>MUL</c>,
    ///             <c>ADDD #CNSND</c>, <c>JSR SNDLD</c>)
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$D0CE</c> (the tables)</item>
    ///     </list>
    /// </remarks>
    /// <param name="random">The source of the random choice.</param>
    public static void PlayCoin(Random random)
    {
        Play(SoundTables.Coin[random.Next(SoundTables.Coin.Count)]);
    }

    /// <summary>
    ///     Plays one of the <see cref="SoundTables.VolumePreview" /> sounds, chosen at random, so that the volume can be
    ///     heard. Port only.
    /// </summary>
    /// <param name="random">The source of the random choice.</param>
    public static void PlayVolumePreview(Random random)
    {
        Play(SoundTables.VolumePreview[random.Next(SoundTables.VolumePreview.Count)]);
    }

    /// <summary>Starts the transporter's hum: the sound made while a brain wave's robots are beamed in.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRT2.ASM</c> <c>TRSPRC</c> ("TRANSPORTER SOUND PROCESS"), started by <c>TRNSTV</c>
    ///             ("START TRANSPORTING")
    ///         </item>
    ///         <item>Disassembly: <c>PLAY_BRAIN_WAVE_WARP_IN_SOUNDS</c> (<c>$4607</c>)</item>
    ///     </list>
    ///     "Transporter" is the arcade's own name for beaming the robots in at the start of a brain wave.
    /// </remarks>
    public static void PlayTransporter()
    {
        if (!Enabled || AttractMuted || _soundEngine is null)
            return;

        _transporterSound.Start(_soundEngine);
    }

    /// <summary>
    ///     Asks for the wave-end music and keeps the voice for its whole play-out (notes §128). The board
    ///     loops that sound until another number arrives, so without the hold the new level's first sound —
    ///     a shot, a robot's step — replaces it wherever the loop has got to, which is the music being "cut
    ///     short". The hold makes the new level's sounds wait for the music to finish.
    /// </summary>
    public static void PlayWaveEnd()
    {
        if (!Enabled || AttractMuted)
            return;

        Play(SoundTables.WaveEnd);
        _soundEngine?.HoldVoice(SoundTuning.WaveEndMusicTicks);
    }

    /// <summary>
    ///     Sends a sound number straight to the board, skipping the priority check and the tables: what the sound test
    ///     page does (<c>SDOUT</c>).
    /// </summary>
    /// <param name="soundNumber">The sound number (<c>SND#</c>), 1 to 63.</param>
    public static void SendDirect(int soundNumber)
    {
        if (!Enabled || AttractMuted)
            return;

        _soundEngine?.SendDirect(soundNumber, 0f);
    }

    /// <summary>
    ///     Switches the sound service off and frees what the sink holds, if it holds anything that needs freeing. Asking for
    ///     a sound afterwards does nothing, until <see cref="Initialise" /> runs again.
    /// </summary>
    public static void Shutdown()
    {
        _familyChaseMusic?.Dispose();
        _familyChaseMusic = null;
        _familyChaseMusicDuration = null;
        _transporterSound.Stop();
        (_audioSink as IDisposable)?.Dispose();
        _audioSink = null;
        _soundEngine = null;
        _isPaused = false;
    }

    /// <summary>Stops the transporter's sends where they are, so that they do not cut across the next sound.</summary>
    public static void StopTransporter()
    {
        _transporterSound.Stop();
    }

    /// <summary>Moves the sound on by one port tick, unless it is paused (<see cref="SetPaused" />).</summary>
    public static void Tick()
    {
        if (!Enabled || AttractMuted || _isPaused || _soundEngine is null)
            return;

        _soundEngine.Tick();
        _transporterSound.Tick(_soundEngine);
    }
}
