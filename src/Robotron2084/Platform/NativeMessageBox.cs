using System.Runtime.InteropServices;
using Robotron2084.Platform.Models;

namespace Robotron2084.Platform;

/// <summary>The desktop message boxes the game shows, for when it cannot carry on: an error, or a question about what to do.</summary>
/// <remarks>
///     A computer with no desktop has nowhere to show a box, so the message is always written to the error output as well.
/// </remarks>
internal static class NativeMessageBox
{
    private const string Title = "Robotron 2084";

    /// <summary>The number of the NO button.</summary>
    private const int NoButtonId = 0;

    /// <summary>The number of the YES button.</summary>
    private const int YesButtonId = 1;

    /// <summary>Shows an error, and waits for the player to close it.</summary>
    /// <param name="message">What went wrong.</param>
    public static void Show(string message)
    {
        Console.Error.WriteLine(message);
        var result = Sdl.ShowSimpleMessageBox(Sdl.MessageBoxError, Title, message, IntPtr.Zero);
        ReportFailure(result);
    }

    /// <summary>Asks the player a question with a YES and a NO button, and waits for the answer.</summary>
    /// <param name="question">The question.</param>
    /// <returns>True for YES. The Return and Escape keys, closing the box, and a box that cannot be shown are all NO.</returns>
    public static bool IsAnsweredYes(string question)
    {
        Console.Error.WriteLine(question);
        var title = Marshal.StringToCoTaskMemUTF8(Title);
        var message = Marshal.StringToCoTaskMemUTF8(question);
        var yes = Marshal.StringToCoTaskMemUTF8("YES");
        var no = Marshal.StringToCoTaskMemUTF8("NO");
        try
        {
            SdlMessageBoxButton[] buttons =
            [
                new() { ButtonId = YesButtonId, Text = yes },
                new() { ButtonId = NoButtonId, Text = no, Flags = Sdl.MessageBoxButtonReturnKey | Sdl.MessageBoxButtonEscapeKey }
            ];
            return GetPressedButtonId(title, message, buttons) == YesButtonId;
        }
        finally
        {
            Marshal.FreeCoTaskMem(title);
            Marshal.FreeCoTaskMem(message);
            Marshal.FreeCoTaskMem(yes);
            Marshal.FreeCoTaskMem(no);
        }
    }

    /// <summary>Shows a warning with buttons, and gets the number of the one the player presses.</summary>
    /// <param name="title">The words in the title bar, in UTF-8.</param>
    /// <param name="message">The message, in UTF-8.</param>
    /// <param name="buttons">The buttons, from the left.</param>
    /// <returns>The button's number, or <see cref="NoButtonId" /> when the box could not be shown.</returns>
    private static int GetPressedButtonId(IntPtr title, IntPtr message, SdlMessageBoxButton[] buttons)
    {
        // SDL reads the buttons through a pointer, so the array must not move while the box is open.
        var pinnedButtons = GCHandle.Alloc(buttons, GCHandleType.Pinned);
        try
        {
            var sdlMessageBox = new SdlMessageBox
            {
                Flags = Sdl.MessageBoxWarning | Sdl.MessageBoxButtonsLeftToRight,
                Title = title,
                Message = message,
                ButtonCount = buttons.Length,
                Buttons = pinnedButtons.AddrOfPinnedObject()
            };
            var result = Sdl.ShowMessageBox(sdlMessageBox, out var buttonId);
            ReportFailure(result);
            return result == Sdl.Success ? buttonId : NoButtonId;
        }
        finally
        {
            pinnedButtons.Free();
        }
    }

    /// <summary>Writes to the error output when a message box could not be shown.</summary>
    /// <param name="result">What SDL returned.</param>
    private static void ReportFailure(int result)
    {
        if (result != Sdl.Success)
            Console.Error.WriteLine($"Could not show the message box (SDL returned {result}).");
    }
}
