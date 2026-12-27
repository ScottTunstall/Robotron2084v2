using Microsoft.Xna.Framework.Input;

namespace Robotron2084.Input.Extensions;

/// <summary>Questions for a <see cref="KeyboardState" />.</summary>
public static class KeyboardStateExtensions
{
    /// <summary>Says whether either Alt key is held. Alt+Enter is the full-screen key, so Enter does nothing else while Alt is held.</summary>
    /// <param name="keyboardState">The keyboard.</param>
    public static bool IsAltHeld(this KeyboardState keyboardState)
    {
        return keyboardState.IsKeyDown(Keys.LeftAlt) || keyboardState.IsKeyDown(Keys.RightAlt);
    }
}
