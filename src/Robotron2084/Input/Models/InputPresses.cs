using Microsoft.Xna.Framework.Input;

namespace Robotron2084.Input.Models;

/// <summary>What went down this tick: the keys and the controllers' buttons that are down now and were not on the tick before.</summary>
/// <param name="Now">This tick's input.</param>
/// <param name="Previous">The input on the tick before.</param>
public readonly record struct InputPresses(InputSnapshot Now, InputSnapshot Previous)
{
    /// <summary>
    ///     Says whether a button went down on either controller. A push of a stick counts as a button, such as
    ///     <see cref="Buttons.LeftThumbstickUp" />.
    /// </summary>
    /// <param name="button">The button.</param>
    public bool WasButtonPressed(Buttons button)
    {
        var isPadOnePressed = Now.PlayerOneGamePadState.IsButtonDown(button) && !Previous.PlayerOneGamePadState.IsButtonDown(button);
        var isPadTwoPressed = Now.PlayerTwoGamePadState.IsButtonDown(button) && !Previous.PlayerTwoGamePadState.IsButtonDown(button);
        return isPadOnePressed || isPadTwoPressed;
    }

    /// <summary>Says whether a key went down.</summary>
    /// <param name="key">The key.</param>
    public bool WasKeyPressed(Keys key)
    {
        return Now.KeyboardState.IsKeyDown(key) && !Previous.KeyboardState.IsKeyDown(key);
    }

    /// <summary>Says whether a key, or any of some buttons on either controller, went down.</summary>
    /// <param name="key">The key.</param>
    /// <param name="buttons">The buttons.</param>
    public bool WasPressed(Keys key, params ReadOnlySpan<Buttons> buttons)
    {
        foreach (var button in buttons)
        {
            if (WasButtonPressed(button))
                return true;
        }

        return WasKeyPressed(key);
    }
}
