using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using Robotron2084.Tuning;

namespace Robotron2084.Audio;

/// <summary>
///     Plays the sound board through the computer's speakers, in stereo. Each port tick it runs the board
///     for one tick's worth of time and queues what the board played.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRS22.ASM</c>, routine <c>SNDOUT</c> (where the main board hands a sound
///             number to the sound board).
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$D3B6</c>.</item>
///     </list>
///     A couple of ticks of sound are kept queued so a slow frame does not leave a gap. If the game runs
///     ahead and the queue grows, the extra audio is dropped rather than letting the sound fall behind
///     the sprite.
/// </remarks>
public sealed class SoundBoardAudioSink : IAudioSink, IDisposable
{
    /// <summary>
    ///     Samples per output frame: left and right. It is multiplied by <see cref="SamplesPerPortTick" /> to give the
    ///     size of <see cref="_stereoSamples" />.
    /// </summary>
    private const int ChannelsPerFrame = 2;

    /// <summary>Queued ticks of sound at which a new tick is dropped, so the sound does not lag the screen.</summary>
    private const int MaximumQueuedTicks = 4;

    /// <summary>Queued ticks of sound below which another tick is made at once, so the speakers never run dry.</summary>
    private const int MinimumQueuedTicks = 2;

    /// <summary>
    ///     How many byte buffers are handed to the speakers in turn: one for each tick that can be queued, and one spare to
    ///     fill.
    /// </summary>
    /// <remarks>
    ///     Some MonoGame back ends keep reading a submitted buffer until it has played, so a buffer is not filled again
    ///     until every tick that could still be queued has been sent after it.
    /// </remarks>
    private const int PcmBufferCount = MaximumQueuedTicks + 1;

    /// <summary>Samples a second sent to the speakers.</summary>
    private const int SampleRate = 44_100;

    /// <summary>
    ///     Samples in one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. It is the size of
    ///     <see cref="_monoSamples" />, and it is multiplied by <see cref="ChannelsPerFrame" /> to give the size of
    ///     <see cref="_stereoSamples" />.
    /// </summary>
    private const int SamplesPerPortTick = SampleRate / Robotron2084.Core.ArcadeClock.PortTicksPerSecond;

    private readonly BoardVolumeDuringSpeech _boardVolumeDuringSpeech = new();
    private DynamicSoundEffectInstance _dynamicSoundEffectInstance;
    private readonly Func<float> _getVolumeShare;
    private readonly Func<bool> _isSpeechTalking;
    private readonly float[] _monoSamples = new float[SamplesPerPortTick];

    /// <summary>
    ///     The byte buffers the speakers are given, used in turn and never made again, so the sound makes no garbage on
    ///     each tick.
    /// </summary>
    private readonly byte[][] _pcmBuffers = CreatePcmBuffers();

    private int _nextPcmBufferIndex;
    private readonly ISoundBoard _soundBoard;
    private readonly SoundBoardRenderer _soundBoardRenderer;
    private readonly StereoPanner _stereoPanner = new();
    private readonly short[] _stereoSamples = new short[SamplesPerPortTick * ChannelsPerFrame];

    /// <summary>
    ///     Starts playing a sound board through the speakers. The board is turned down while the speech talks (see
    ///     <see cref="BoardVolumeDuringSpeech" />).
    /// </summary>
    /// <param name="soundBoard">The sound board.</param>
    /// <param name="isSpeechTalking">Says whether the speech is saying something, or waiting to say the next part of it.</param>
    /// <param name="getVolumeShare">Gets how loud the board is set to play, from 0 (silent) to 1 (full volume).</param>
    /// <exception cref="NoAudioHardwareException">The computer has no sound output.</exception>
    public SoundBoardAudioSink(ISoundBoard soundBoard, Func<bool> isSpeechTalking, Func<float> getVolumeShare)
    {
        _soundBoard = soundBoard;
        _isSpeechTalking = isSpeechTalking;
        _getVolumeShare = getVolumeShare;
        _soundBoardRenderer = new SoundBoardRenderer(soundBoard, SampleRate);
        _dynamicSoundEffectInstance = new DynamicSoundEffectInstance(SampleRate, AudioChannels.Stereo);
        for (var tick = 0; tick < MinimumQueuedTicks; tick++)
            QueueOnePortTick();

        _dynamicSoundEffectInstance.Play();
    }

    /// <summary>Stops the sound and frees the speakers' audio instance and its queued sound.</summary>
    public void Dispose()
    {
        _dynamicSoundEffectInstance.Stop();
        _dynamicSoundEffectInstance.Dispose();
    }

    /// <inheritdoc />
    public bool IsPlaying()
    {
        return _soundBoard.IsPlaying();
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (_dynamicSoundEffectInstance.State == SoundState.Playing)
            _dynamicSoundEffectInstance.Pause();
    }

    /// <inheritdoc />
    public void Resume()
    {
        if (_dynamicSoundEffectInstance.State == SoundState.Paused)
            _dynamicSoundEffectInstance.Resume();
    }

    /// <summary>Sends a sound number to the board and moves the sound to where it is heard.</summary>
    /// <param name="soundNumber">The sound number (the original source's <c>SND#</c>), 0 to 63.</param>
    /// <param name="pan">Where the sound is heard: -1 is wholly left, 0 the middle, 1 wholly right.</param>
    public void SendSoundNumber(int soundNumber, float pan)
    {
        _stereoPanner.PanTo(pan);
        _soundBoard.SendSoundNumber(soundNumber);
    }

    /// <inheritdoc />
    public void StopAllSounds()
    {
        _soundBoard.Stop();
        _soundBoardRenderer.Reset();
        _dynamicSoundEffectInstance.Stop();
        _dynamicSoundEffectInstance.Dispose();
        _dynamicSoundEffectInstance = new DynamicSoundEffectInstance(SampleRate, AudioChannels.Stereo);
        for (var tick = 0; tick < MinimumQueuedTicks; tick++)
            QueueOnePortTick();

        _dynamicSoundEffectInstance.Play();
    }

    /// <summary>Runs the board for one port tick and queues what it played, topping the queue up if it is running low.</summary>
    public void Tick()
    {
        QueueOnePortTick();
        while (_dynamicSoundEffectInstance.PendingBufferCount < MinimumQueuedTicks)
            QueueOnePortTick();
    }

    /// <summary>Runs the board for one port tick and queues the sound, unless the queue is already full.</summary>
    private void QueueOnePortTick()
    {
        _soundBoardRenderer.Render(_monoSamples);
        _boardVolumeDuringSpeech.Advance(_isSpeechTalking());
        var volume = SoundTuning.BoardVolume * _getVolumeShare() * _boardVolumeDuringSpeech.Volume;
        _stereoPanner.Spread(_monoSamples, volume, _stereoSamples);
        if (_dynamicSoundEffectInstance.PendingBufferCount >= MaximumQueuedTicks)
            return;

        var pcmBuffer = _pcmBuffers[_nextPcmBufferIndex];
        _nextPcmBufferIndex = (_nextPcmBufferIndex + 1) % PcmBufferCount;
        MemoryMarshal.AsBytes(_stereoSamples.AsSpan()).CopyTo(pcmBuffer);
        _dynamicSoundEffectInstance.SubmitBuffer(pcmBuffer);
    }

    /// <summary>Makes the byte buffers the speakers are given in turn, each big enough for one tick of stereo sound.</summary>
    private static byte[][] CreatePcmBuffers()
    {
        var pcmBuffers = new byte[PcmBufferCount][];
        for (var i = 0; i < PcmBufferCount; i++)
            pcmBuffers[i] = new byte[SamplesPerPortTick * ChannelsPerFrame * sizeof(short)];

        return pcmBuffers;
    }
}
