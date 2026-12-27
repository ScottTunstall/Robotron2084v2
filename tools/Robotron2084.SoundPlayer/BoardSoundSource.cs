using Robotron2084.Audio;

namespace Robotron2084.SoundPlayer;

/// <summary>Plays a command on a sound board through the game's own sequencer, a port tick at a time.</summary>
internal sealed class BoardSoundSource : ISoundSource
{
    private readonly BoardSink _boardSink;
    private readonly SoundEngine _soundEngine;
    private readonly ISoundCommand _soundCommand;

    /// <summary>Starts the command on a board.</summary>
    /// <param name="soundBoard">The sound board.</param>
    /// <param name="soundCommand">What to play.</param>
    public BoardSoundSource(ISoundBoard soundBoard, ISoundCommand soundCommand)
    {
        var soundBoardRenderer = new SoundBoardRenderer(soundBoard, PlayerAudio.SampleRate);
        _boardSink = new BoardSink(soundBoard, soundBoardRenderer);
        _soundEngine = new SoundEngine(_boardSink);
        _soundCommand = soundCommand;
        _soundCommand.Start(_soundEngine);
    }

    /// <summary>Moves the sequencer and the board on by one port tick, in the game's order, and copies out what was heard.</summary>
    /// <param name="samples">The buffer: one port tick of samples.</param>
    public void RenderPortTick(Span<float> samples)
    {
        _soundEngine.Tick();
        _soundCommand.Tick(_soundEngine);
        _boardSink.LastPortTick.CopyTo(samples);
    }
}
