using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Core.Models;
using Robotron2084.Input.Models;

namespace Robotron2084.Input;

/// <summary>
///     Turns "what went down since the last tick" into an <see cref="InputBinding" />
///     (notes §101) — the DEFINE INPUTS page's capture step, kept MonoGame-free apart from
///     the two state structs so it can be unit-tested with snapshots built by hand.
/// </summary>
public static class ControlCapture
{
    /// <summary>
    ///     The buttons the page will accept. The sticking-point bits are deliberately NOT
    ///     here: a pushed stick is captured as a stick DIRECTION (which carries the
    ///     direction the player pushed), while these are the real buttons plus the two
    ///     thumb CLICKS, which are separate bits.
    /// </summary>
    private static readonly Buttons[] CapturableButtons =
    [
        Buttons.A,
        Buttons.B,
        Buttons.X,
        Buttons.Y,
        Buttons.LeftShoulder,
        Buttons.RightShoulder,
        Buttons.LeftStick,
        Buttons.RightStick,
        Buttons.Back,
        Buttons.Start,
        Buttons.BigButton,
        Buttons.DPadUp,
        Buttons.DPadDown,
        Buttons.DPadLeft,
        Buttons.DPadRight
    ];

    /// <summary>
    ///     The first input that went DOWN between the two snapshots, or
    ///     <see cref="InputBinding.None" />. Keys are checked before pads, and the two pads
    ///     in order, so a key press captured on the same tick as a stick push wins — which
    ///     is the common case on a keyboard-defining pass.
    /// </summary>
    public static InputBinding GetNewlyPressed(InputSnapshot previous, InputSnapshot current)
    {
        if (GetNewlyPressedKey(previous.KeyboardState, current.KeyboardState) is { } key)
            return InputBinding.CreateKey(key);

        var stickBinding = GetNewlyPressedStickOnAnyPad(previous, current);
        return stickBinding.Kind != InputBindingKind.None ? stickBinding : GetNewlyPressedButtonOnAnyPad(previous, current);
    }

    private static InputBinding GetNewlyPressedStickOnAnyPad(InputSnapshot previous, InputSnapshot current)
    {
        for (var pad = 0; pad < ControlSettings.PlayerCount; pad++)
        {
            var stickBinding = GetNewlyPressedStick(pad, previous, current);
            if (stickBinding.Kind != InputBindingKind.None)
                return stickBinding;
        }

        return InputBinding.None;
    }

    private static InputBinding GetNewlyPressedButtonOnAnyPad(InputSnapshot previous, InputSnapshot current)
    {
        for (var pad = 0; pad < ControlSettings.PlayerCount; pad++)
        {
            var buttonBinding = GetNewlyPressedButton(pad, previous, current);
            if (buttonBinding.Kind != InputBindingKind.None)
                return buttonBinding;
        }

        return InputBinding.None;
    }

    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked on every tick while an input is being defined: LINQ would make a delegate and an iterator each time.")]
    private static InputBinding GetNewlyPressedButton(int padIndex, InputSnapshot previous, InputSnapshot current)
    {
        var previousPad = previous.GetPad(padIndex);
        var currentPad = current.GetPad(padIndex);

        foreach (var button in CapturableButtons)
            if (currentPad.IsButtonDown(button) && !previousPad.IsButtonDown(button))
                return InputBinding.CreateButton(padIndex, button);

        return InputBinding.None;
    }

    /// <summary>The key that went down, or null for none. When several did, it is the first in <see cref="Keys" /> order, so the result is deterministic.</summary>
    private static Keys? GetNewlyPressedKey(KeyboardState previousKeyboardState, KeyboardState currentKeyboardState)
    {
        Keys? firstKey = null;
        foreach (var key in currentKeyboardState.GetPressedKeys())
        {
            var isEarlier = firstKey is null || key < firstKey;
            if (isEarlier && !previousKeyboardState.IsKeyDown(key))
                firstKey = key;
        }

        return firstKey;
    }

    private static InputBinding GetNewlyPressedStick(int padIndex, InputSnapshot previous, InputSnapshot current)
    {
        var previousPad = previous.GetPad(padIndex);
        var currentPad = current.GetPad(padIndex);

        foreach (var isRightStick in (bool[])[false, true])
        {
            var direction = GamePadSticks.Read(currentPad, isRightStick);
            if (direction != IntVector2.Zero && direction != GamePadSticks.Read(previousPad, isRightStick))
                return InputBinding.CreateStick(padIndex, isRightStick, direction.X, direction.Y);
        }

        return InputBinding.None;
    }
}
