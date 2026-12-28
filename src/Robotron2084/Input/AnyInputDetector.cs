using System.Collections.Immutable;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Extensions;

namespace Robotron2084.Input;

/// <summary>Notices when anything at all is pressed: any key but Escape, or any button, pad, trigger or stick of any gamepad.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Something that is already down on the first look does not count until it is let go and pressed again.</item>
///         <item>Nothing on the keyboard counts while Alt is held, because Alt+Enter is the full-screen key.</item>
///         <item>Escape never counts, because it is the key that goes back.</item>
///     </list>
/// </remarks>
internal sealed class AnyInputDetector
{
    /// <summary>How far a trigger must be pulled to count as pressed. 1 is all the way.</summary>
    private const float TriggerThreshold = 0.5f;

    /// <summary>Everything on a gamepad that is either down or not. A push of a stick is one of them, but a pull of a trigger is not.</summary>
    private static readonly ImmutableArray<Buttons> AllButtons =
        [.. Enum.GetValues<Buttons>().Where(button => button != Buttons.None)];

    /// <summary>What every gamepad was doing on the last look, or null before the first.</summary>
    private IReadOnlyList<GamePadState>? _previousGamePadStates;

    private KeyboardState _previousKeyboardState;

    /// <summary>Takes a look at the inputs, and remembers them for the next.</summary>
    /// <param name="keyboardState">The keyboard.</param>
    /// <param name="gamePadStates">The gamepads, as many and in the same order every time.</param>
    /// <returns>True when something is down now and was not on the last look.</returns>
    public bool Advance(KeyboardState keyboardState, IReadOnlyList<GamePadState> gamePadStates)
    {
        var previousKeyboardState = _previousKeyboardState;
        var previousGamePadStates = _previousGamePadStates;
        _previousKeyboardState = keyboardState;
        _previousGamePadStates = gamePadStates;

        if (previousGamePadStates is null)
            return false;

        return WasAnyKeyPressed(keyboardState, previousKeyboardState)
               || gamePadStates.Zip(previousGamePadStates, WasAnythingPressed).Any(wasPressed => wasPressed);
    }

    /// <summary>Says whether either trigger of a gamepad is pulled.</summary>
    private static bool IsTriggerPulled(GamePadState gamePadState)
    {
        return gamePadState.Triggers.Left > TriggerThreshold || gamePadState.Triggers.Right > TriggerThreshold;
    }

    /// <summary>Says whether anything on one gamepad was pressed or pushed.</summary>
    private static bool WasAnythingPressed(GamePadState gamePadState, GamePadState previousGamePadState)
    {
        if (IsTriggerPulled(gamePadState) && !IsTriggerPulled(previousGamePadState))
            return true;

        return AllButtons.Any(button => gamePadState.IsButtonDown(button) && !previousGamePadState.IsButtonDown(button));
    }

    /// <summary>Says whether a key other than Escape went down, with Alt not held.</summary>
    private static bool WasAnyKeyPressed(KeyboardState keyboardState, KeyboardState previousKeyboardState)
    {
        return !keyboardState.IsAltHeld()
               && keyboardState.GetPressedKeys().Any(key => key != Keys.Escape && !previousKeyboardState.IsKeyDown(key));
    }
}
