using Microsoft.Xna.Framework.Audio;
using Robotron2084.SoundPlayer.Emulation;

namespace Robotron2084.SoundPlayer;

/// <summary>
///     Robotron sound player: plays the arcade's sounds by running the real sound ROM on an emulated sound
///     board. Run it with no words for a menu.
/// </summary>
internal static class Program
{
    /// <summary>The exit code for a command line that could not be acted on.</summary>
    private const int BadCommandLine = 1;

    /// <summary>The exit code for a missing sound ROM or a computer with no sound output.</summary>
    private const int CannotPlay = 2;

    /// <summary>The exit code for success.</summary>
    private const int Success = 0;

    /// <summary>Says what was wrong, then how to use the player.</summary>
    /// <param name="message">What was wrong.</param>
    /// <returns>The exit code for a bad command line.</returns>
    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine();
        PrintUsage();
        return BadCommandLine;
    }

    /// <summary>Reads the command line and does what it asks.</summary>
    /// <param name="args">The words after the player's name.</param>
    /// <returns>An exit code.</returns>
    private static int Main(string[] args)
    {
        var commandLine = new CommandLine(args);
        if (commandLine.Error is not null)
            return Fail(commandLine.Error);

        switch (commandLine.Command)
        {
            case "help" or "-h" or "-?" or "/?":
                PrintUsage();
                return Success;

            case "list":
                CatalogPrinter.Print(new SoundCatalog());
                return Success;

            case null or "play":
                return PlayOrShowMenu(commandLine);

            default:
                return Fail($"Unknown command '{commandLine.Command}'.");
        }
    }

    /// <summary>Plays one sound, or runs the menu when there is none.</summary>
    /// <param name="soundCatalog">What can be played.</param>
    /// <param name="soundCommand">The sound to play, or null for the menu.</param>
    /// <param name="commandLine">The command line, for its options.</param>
    /// <param name="soundPlayback">Plays a sound.</param>
    /// <returns>An exit code.</returns>
    private static int Play(SoundCatalog soundCatalog, ISoundCommand? soundCommand, CommandLine commandLine,
        SoundPlayback soundPlayback)
    {
        if (soundCommand is not null && commandLine.WavPath is not null)
            return WriteToFile(soundPlayback, soundCommand, commandLine);

        try
        {
            if (soundCommand is null)
            {
                InteractiveMenu.Run(soundCatalog, soundPlayback, commandLine.Seconds);
                return Success;
            }

            soundPlayback.PlayToSpeakers(soundCommand, commandLine.Seconds);
            return Success;
        }
        catch (NoAudioHardwareException)
        {
            Console.Error.WriteLine(
                "This computer has no sound output. Use --wav <file> to write the sound to a file instead.");
            return CannotPlay;
        }
    }

    /// <summary>Writes one sound to the WAV file the command line names.</summary>
    /// <param name="soundPlayback">Plays a sound.</param>
    /// <param name="soundCommand">The sound to write.</param>
    /// <param name="commandLine">The command line, which names the file.</param>
    /// <returns>An exit code.</returns>
    private static int WriteToFile(SoundPlayback soundPlayback, ISoundCommand soundCommand, CommandLine commandLine)
    {
        try
        {
            soundPlayback.WriteToFile(soundCommand, commandLine.Seconds, commandLine.WavPath!);
            return Success;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"The file {commandLine.WavPath} could not be written: {exception.Message}");
            return CannotPlay;
        }
    }

    /// <summary>Plays the sound the command line names, or shows the menu when it names none.</summary>
    /// <param name="commandLine">The command line.</param>
    /// <returns>An exit code.</returns>
    private static int PlayOrShowMenu(CommandLine commandLine)
    {
        if (commandLine.Command != "play" && commandLine.WavPath is not null)
            return Fail("--wav needs a sound to write. Run 'Robotron2084.SoundPlayer play <sound> --wav <file>'.");

        var soundCatalog = new SoundCatalog();
        ISoundCommand? soundCommand = null;
        if (commandLine.Command == "play")
        {
            soundCommand = soundCatalog.Find(commandLine.Choice ?? string.Empty);
            if (soundCommand is null)
                return Fail(
                    $"There is no sound called '{commandLine.Choice}'. Run 'Robotron2084.SoundPlayer list' to see them all.");
        }

        var romPath = SoundRomLocator.Find(commandLine.RomPath);
        if (romPath is null)
        {
            Console.Error.WriteLine(
                $"The sound ROM ({SoundRomLocator.RomFileName}) was not found. Copy it into ref/rom, or pass --rom <file>.");
            return CannotPlay;
        }

        byte[] romBytes;
        try
        {
            romBytes = File.ReadAllBytes(romPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"The sound ROM {romPath} could not be read: {exception.Message}");
            return CannotPlay;
        }

        if (romBytes.Length != EmulatedSoundBoard.RomLength)
        {
            Console.Error.WriteLine(
                $"The sound ROM {romPath} is {romBytes.Length} bytes long. It must be {EmulatedSoundBoard.RomLength} bytes.");
            return CannotPlay;
        }

        return Play(soundCatalog, soundCommand, commandLine, new SoundPlayback(romBytes));
    }

    /// <summary>Prints how to use the player.</summary>
    private static void PrintUsage()
    {
        Console.WriteLine("""
                          Robotron sound player: plays the arcade's sounds on an emulated sound board running the real
                          sound ROM.

                          Usage:
                            Robotron2084.SoundPlayer                      a menu: pick sounds to play, one after another
                            Robotron2084.SoundPlayer list                 list every sound
                            Robotron2084.SoundPlayer play <sound>         play one sound, then stop

                          <sound> is a name from the list (WaveEnd, PlayerLaser, TransporterSound ...), its number in the
                          list, or one of the board's sound numbers written $0E, 0x0E or #14.

                          Options:
                            --seconds <n>   play for exactly n seconds (otherwise: until it goes quiet, at most 15 s)
                            --wav <file>    write the sound to a WAV file instead of playing it
                            --rom <file>    the sound ROM (otherwise: looked for in ref/rom)

                          Press any key while a sound plays to stop it.
                          """);
    }
}
