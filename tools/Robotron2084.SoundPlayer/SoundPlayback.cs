using System.Globalization;
using Robotron2084.SoundPlayer.Emulation;

namespace Robotron2084.SoundPlayer;

/// <summary>Plays one command on the emulated board, through the speakers or into a WAV file, and says how it went.</summary>
/// <param name="soundRom">The sound ROM's bytes.</param>
internal sealed class SoundPlayback(byte[] soundRom)
{
    /// <summary>Plays a command through the speakers until it ends, its time runs out, or a key is pressed.</summary>
    /// <param name="soundCommand">What to play.</param>
    /// <param name="seconds">How long to play, or null to stop when it goes quiet.</param>
    public void PlayToSpeakers(ISoundCommand soundCommand, double? seconds)
    {
        var playbackLength = new PlaybackLength(seconds);
        Console.WriteLine($"Playing {soundCommand.Name} ({soundCommand.Description}). Press any key to stop.");
        var wasStopped = SpeakerOutput.Play(StartSource(soundCommand), playbackLength);
        Console.WriteLine(wasStopped ? "Stopped." : DescribeEnding(playbackLength, seconds));
    }

    /// <summary>Writes a command to a WAV file.</summary>
    /// <param name="soundCommand">What to play.</param>
    /// <param name="seconds">How long to write, or null to stop when it goes quiet.</param>
    /// <param name="wavPath">The file to write.</param>
    public void WriteToFile(ISoundCommand soundCommand, double? seconds, string wavPath)
    {
        var playbackLength = new PlaybackLength(seconds);
        WavFileWriter.Write(wavPath, StartSource(soundCommand), playbackLength);
        Console.WriteLine($"Wrote {soundCommand.Name} to {wavPath}. {DescribeEnding(playbackLength, seconds)}");
    }

    /// <summary>Says why the sound stopped.</summary>
    /// <param name="playbackLength">The length that stopped it.</param>
    /// <param name="seconds">The time the user gave, or null.</param>
    private static string DescribeEnding(PlaybackLength playbackLength, double? seconds)
    {
        var heard = playbackLength.HeardSeconds.ToString("F1", CultureInfo.InvariantCulture);
        if (seconds is not null)
            return $"Played {heard} s, as asked.";

        if (playbackLength.FellSilent)
            return $"It went quiet after {heard} s.";

        return
            $"Still sounding at the {PlaybackLength.LimitSeconds} s limit: this sound does not stop by itself. Use --seconds to hear more.";
    }

    /// <summary>Switches a fresh emulated board on and starts the command on it.</summary>
    /// <param name="soundCommand">What to play.</param>
    private BoardSoundSource StartSource(ISoundCommand soundCommand)
    {
        return new BoardSoundSource(new EmulatedSoundBoard(soundRom), soundCommand);
    }
}
