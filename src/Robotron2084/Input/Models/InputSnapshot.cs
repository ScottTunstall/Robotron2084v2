using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Robotron2084.Input.Models;

/// <summary>One tick's raw hardware, as the definitions page and the game read it.</summary>
/// <param name="KeyboardState">The keyboard.</param>
/// <param name="PlayerOneGamePadState">The first gamepad.</param>
/// <param name="PlayerTwoGamePadState">The second gamepad.</param>
public readonly record struct InputSnapshot(KeyboardState KeyboardState, GamePadState PlayerOneGamePadState, GamePadState PlayerTwoGamePadState)
{
    /// <summary>Gets the state of one gamepad.</summary>
    /// <param name="padIndex">0 for the first gamepad, 1 for the second.</param>
    /// <returns>The state of that gamepad.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="padIndex" /> is not 0 or 1.</exception>
    public GamePadState GetPad(int padIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(padIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(padIndex, 1);
        if (padIndex == 1)
            return PlayerTwoGamePadState;

        return PlayerOneGamePadState;
    }

    /// <summary>Reads the live keyboard and both gamepads.</summary>
    /// <returns>What they are doing now.</returns>
    public static InputSnapshot Read()
    {
        return new InputSnapshot(
            Keyboard.GetState(),
            GamePad.GetState(PlayerIndex.One),
            GamePad.GetState(PlayerIndex.Two));
    }
}
