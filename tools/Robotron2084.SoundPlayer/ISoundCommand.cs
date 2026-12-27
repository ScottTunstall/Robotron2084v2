using Robotron2084.Audio;

namespace Robotron2084.SoundPlayer;

/// <summary>A command to play something: one of the game's sounds, or one of the board's sound numbers.</summary>
/// <remarks>The Command pattern: the code that runs one is given it, and does not know which sound it plays or how.</remarks>
internal interface ISoundCommand
{
    /// <summary>A short line saying what it is.</summary>
    string Description { get; }

    /// <summary>The name the user picks it by.</summary>
    string Name { get; }

    /// <summary>Asks the sequencer for the sound.</summary>
    /// <param name="soundEngine">The sequencer that sends sound numbers to the board.</param>
    void Start(SoundEngine soundEngine);

    /// <summary>Moves the command on by one port tick, for sounds that keep sending after they start.</summary>
    /// <param name="soundEngine">The sequencer that sends sound numbers to the board.</param>
    void Tick(SoundEngine soundEngine);
}
