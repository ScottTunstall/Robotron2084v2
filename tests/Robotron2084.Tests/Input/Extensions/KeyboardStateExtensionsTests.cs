using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Extensions;
using Xunit;

namespace Robotron2084.Tests.Input.Extensions;

/// <summary>Either Alt key counts as Alt, whatever else is held.</summary>
public sealed class KeyboardStateExtensionsTests
{
    [Theory]
    [InlineData(true, Keys.LeftAlt)]
    [InlineData(true, Keys.RightAlt)]
    [InlineData(true, Keys.LeftAlt, Keys.Enter)]
    [InlineData(false)]
    [InlineData(false, Keys.Enter)]
    [InlineData(false, Keys.LeftControl, Keys.RightShift)]
    public void IsAltHeld_IsTrueForEitherAltKeyOnly(bool expected, params Keys[] keys)
    {
        var keyboardState = new KeyboardState(keys);

        Assert.Equal(expected, keyboardState.IsAltHeld());
    }
}
