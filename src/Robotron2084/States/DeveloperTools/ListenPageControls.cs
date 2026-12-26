using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Models;

namespace Robotron2084.States.DeveloperTools;

/// <summary>
///     The controls of the pages that play one thing at a time: the SOUND TEST page (<see cref="SoundTestState" />) and
///     the
///     SPEECH TEST pages (<see cref="SpeechTestState" />). Port only.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>On: Enter, Space, Right or Down; or a controller's A button, or its pad or left stick, right or down.</item>
///         <item>Back: Left or Up; or a controller's pad or left stick, left or up.</item>
///         <item>AUTO UP on or off: A on the keyboard, or a controller's Y button.</item>
///         <item>Close the page: F10, or a controller's B button. Escape closes it too, but the game itself sees to that.</item>
///     </list>
/// </remarks>
public static class ListenPageControls
{
    /// <summary>The line that tells the player how to go on and back with the keyboard.</summary>
    public const string AdvanceLine = "ENTER SPACE RIGHT DOWN - ADVANCE   LEFT UP - BACK";

    /// <summary>The line that tells the player how to switch AUTO UP with the keyboard.</summary>
    public const string AutoLine = "A - AUTO UP";

    /// <summary>The line that tells the player how to close the page.</summary>
    public const string ExitLine = "ESC OR F10 OR JOYPAD B - DEVELOPER TOOLS";

    /// <summary>The line that tells the player how to use a controller.</summary>
    public const string JoypadLine = "JOYPAD STICK - ADVANCE OR BACK   JOYPAD Y - AUTO UP";

    /// <summary>Gets how far to move through the list: 1 for on, -1 for back, and 0 to stay.</summary>
    /// <param name="presses">What went down this tick.</param>
    public static int GetStep(InputPresses presses)
    {
        if (WasOnPressed(presses))
            return 1;

        if (presses.WasPressed(Keys.Left, Buttons.DPadLeft, Buttons.LeftThumbstickLeft) ||
            presses.WasPressed(Keys.Up, Buttons.DPadUp, Buttons.LeftThumbstickUp))
            return -1;

        return 0;
    }

    /// <summary>Says whether AUTO UP was switched.</summary>
    /// <param name="presses">What went down this tick.</param>
    public static bool WasAutoUpPressed(InputPresses presses)
    {
        return presses.WasPressed(Keys.A, Buttons.Y);
    }

    /// <summary>Says whether the page was closed.</summary>
    /// <param name="presses">What went down this tick.</param>
    public static bool WasClosePressed(InputPresses presses)
    {
        return presses.WasPressed(Keys.F10, Buttons.B);
    }

    /// <summary>Says whether any of the controls that go on were pressed.</summary>
    private static bool WasOnPressed(InputPresses presses)
    {
        return presses.WasPressed(Keys.Enter, Buttons.A) || presses.WasKeyPressed(Keys.Space) ||
               presses.WasPressed(Keys.Right, Buttons.DPadRight, Buttons.LeftThumbstickRight) ||
               presses.WasPressed(Keys.Down, Buttons.DPadDown, Buttons.LeftThumbstickDown);
    }
}
