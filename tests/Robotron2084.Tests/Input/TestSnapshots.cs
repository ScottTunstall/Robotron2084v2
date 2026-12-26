using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Models;

namespace Robotron2084.Tests.Input;

/// <summary>One tick's input for the tests: some keys, or the first or the second controller.</summary>
internal static class TestSnapshots
{
    /// <summary>Nothing is pressed on anything.</summary>
    public static readonly InputSnapshot Nothing = WithKeys();

    /// <summary>Only these keys are down.</summary>
    public static InputSnapshot WithKeys(params Keys[] keys)
    {
        return new InputSnapshot(new KeyboardState(keys), new GamePadState(), new GamePadState());
    }

    /// <summary>Only one controller is in use.</summary>
    /// <param name="gamePadState">What it is doing.</param>
    /// <param name="padIndex">0 for the first controller, 1 for the second.</param>
    public static InputSnapshot WithPad(GamePadState gamePadState, int padIndex = 0)
    {
        if (padIndex == 0)
            return new InputSnapshot(new KeyboardState(), gamePadState, new GamePadState());

        return new InputSnapshot(new KeyboardState(), new GamePadState(), gamePadState);
    }
}
