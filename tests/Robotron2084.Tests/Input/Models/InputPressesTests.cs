using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Models;
using Xunit;

namespace Robotron2084.Tests.Input.Models;

/// <summary>A press counts on the tick it goes down, and not while it is held.</summary>
public sealed class InputPressesTests
{
    [Fact]
    public void AKey_IsPressedOnlyOnTheTickItGoesDown()
    {
        var down = TestSnapshots.WithKeys(Keys.Enter);

        Assert.True(new InputPresses(down, TestSnapshots.Nothing).WasKeyPressed(Keys.Enter));
        Assert.False(new InputPresses(down, down).WasKeyPressed(Keys.Enter));
        Assert.False(new InputPresses(TestSnapshots.Nothing, down).WasKeyPressed(Keys.Enter));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AButton_OnEitherController_IsPressedOnlyOnTheTickItGoesDown(int padIndex)
    {
        var down = TestSnapshots.WithPad(TestPads.WithButton(Buttons.B), padIndex);

        Assert.True(new InputPresses(down, TestSnapshots.Nothing).WasButtonPressed(Buttons.B));
        Assert.False(new InputPresses(down, down).WasButtonPressed(Buttons.B));
    }

    [Fact]
    public void WasPressed_TakesTheKeyOrAnyOfTheButtons()
    {
        var key = new InputPresses(TestSnapshots.WithKeys(Keys.Up), TestSnapshots.Nothing);
        var button = new InputPresses(TestSnapshots.WithPad(TestPads.WithButton(Buttons.Y)), TestSnapshots.Nothing);

        Assert.True(key.WasPressed(Keys.Up, Buttons.X, Buttons.Y));
        Assert.True(button.WasPressed(Keys.Up, Buttons.X, Buttons.Y));
        Assert.False(button.WasPressed(Keys.Up, Buttons.X));
    }
}
