namespace Robotron2084.SoundPlayer;

/// <summary>Lists the sounds and asks which to play, over and over, until the user quits.</summary>
internal static class InteractiveMenu
{
    /// <summary>Shows the list, then plays each choice until the user types <c>q</c>.</summary>
    /// <param name="soundCatalog">What can be played.</param>
    /// <param name="soundPlayback">Plays a choice.</param>
    /// <param name="seconds">How long to play each one, or null to stop when it goes quiet.</param>
    public static void Run(SoundCatalog soundCatalog, SoundPlayback soundPlayback, double? seconds)
    {
        CatalogPrinter.Print(soundCatalog);
        while (true)
        {
            Console.WriteLine();
            Console.Write("Play which? (a name, a number from the list, $00-$3F, 'list', or 'q' to quit): ");
            var answer = Console.ReadLine()?.Trim();
            if (answer is null || IsQuit(answer))
                return;

            Answer(answer, soundCatalog, soundPlayback, seconds);
        }
    }

    /// <summary>Acts on one answer: shows the list again, plays a sound, or says nothing matched.</summary>
    /// <param name="answer">What the user typed.</param>
    /// <param name="soundCatalog">What can be played.</param>
    /// <param name="soundPlayback">Plays a choice.</param>
    /// <param name="seconds">How long to play, or null to stop when it goes quiet.</param>
    private static void Answer(string answer, SoundCatalog soundCatalog, SoundPlayback soundPlayback, double? seconds)
    {
        if (answer.Length == 0)
            return;

        if (answer.Equals("list", StringComparison.OrdinalIgnoreCase))
        {
            CatalogPrinter.Print(soundCatalog);
            return;
        }

        var soundCommand = soundCatalog.Find(answer);
        if (soundCommand is null)
        {
            Console.WriteLine($"There is no sound called '{answer}'. Type 'list' to see them all.");
            return;
        }

        soundPlayback.PlayToSpeakers(soundCommand, seconds);
    }

    /// <summary>True when the answer asks to quit.</summary>
    /// <param name="answer">What the user typed.</param>
    private static bool IsQuit(string answer)
    {
        return answer.Equals("q", StringComparison.OrdinalIgnoreCase) ||
               answer.Equals("quit", StringComparison.OrdinalIgnoreCase);
    }
}
