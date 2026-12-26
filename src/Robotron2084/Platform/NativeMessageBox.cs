namespace Robotron2084.Platform;

/// <summary>The one desktop message box the game shows: an error, for when the game cannot carry on.</summary>
internal static class NativeMessageBox
{
    private const string Title = "Robotron 2084";

    /// <summary>Shows an error, and waits for the player to close it.</summary>
    /// <param name="message">What went wrong.</param>
    /// <remarks>
    ///     A computer with no desktop has nowhere to show the box, so the message is always written to the error
    ///     output as well.
    /// </remarks>
    public static void Show(string message)
    {
        Console.Error.WriteLine(message);
        var result = Sdl.ShowSimpleMessageBox(Sdl.MessageBoxError, Title, message, IntPtr.Zero);
        if (result != Sdl.Success)
            Console.Error.WriteLine($"Could not show the message box (SDL returned {result}).");
    }
}
