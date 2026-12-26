using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Models;
using Robotron2084.States.DeveloperTools;
using Robotron2084.Tests.Input;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>The controls of the SOUND TEST and SPEECH TEST pages, on the keyboard and on a controller.</summary>
public sealed class ListenPageControlsTests
{
    [Theory]
    [InlineData(Keys.Enter, 1)]
    [InlineData(Keys.Space, 1)]
    [InlineData(Keys.Right, 1)]
    [InlineData(Keys.Down, 1)]
    [InlineData(Keys.Left, -1)]
    [InlineData(Keys.Up, -1)]
    [InlineData(Keys.A, 0)]
    public void TheKeys_GoOnAndBack(Keys key, int step)
    {
        Assert.Equal(step, ListenPageControls.GetStep(Press(TestSnapshots.WithKeys(key))));
    }

    [Theory]
    [InlineData(Buttons.A, 1)]
    [InlineData(Buttons.DPadRight, 1)]
    [InlineData(Buttons.DPadDown, 1)]
    [InlineData(Buttons.DPadLeft, -1)]
    [InlineData(Buttons.DPadUp, -1)]
    [InlineData(Buttons.Y, 0)]
    public void AControllersButtons_GoOnAndBack(Buttons button, int step)
    {
        Assert.Equal(step, ListenPageControls.GetStep(Press(TestSnapshots.WithPad(TestPads.WithButton(button)))));
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(0, -1, 1)]
    [InlineData(-1, 0, -1)]
    [InlineData(0, 1, -1)]
    public void AControllersLeftStick_GoesOnAndBack_OnceForEachPush(float x, float y, int step)
    {
        var pushed = TestSnapshots.WithPad(TestPads.Pad(new Vector2(x, y)));

        Assert.Equal(step, ListenPageControls.GetStep(Press(pushed)));
        Assert.Equal(0, ListenPageControls.GetStep(new InputPresses(pushed, pushed)));
    }

    [Fact]
    public void AutoUp_IsAOnTheKeyboard_AndYOnAController()
    {
        Assert.True(ListenPageControls.WasAutoUpPressed(Press(TestSnapshots.WithKeys(Keys.A))));
        Assert.True(ListenPageControls.WasAutoUpPressed(Press(TestSnapshots.WithPad(TestPads.WithButton(Buttons.Y)))));
        Assert.False(ListenPageControls.WasAutoUpPressed(Press(TestSnapshots.WithPad(TestPads.WithButton(Buttons.A)))));
    }

    /// <summary>Makes the presses of a tick that follows one with nothing pressed.</summary>
    private static InputPresses Press(InputSnapshot now)
    {
        return new InputPresses(now, TestSnapshots.Nothing);
    }
}
