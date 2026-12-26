using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Core.Models;
using Robotron2084.Input.Models;
using Robotron2084.States.SpriteTest;
using Robotron2084.Tests.Input;
using Xunit;

namespace Robotron2084.Tests.States.SpriteTest;

/// <summary>The SPRITE TEST page's controls: Up and Down choose a sprite, and Ctrl with the arrow keys, or a controller, steers it.</summary>
public sealed class SpriteTestControlsTests
{
    [Theory]
    [InlineData(Keys.Down, 1)]
    [InlineData(Keys.Up, -1)]
    [InlineData(Keys.Enter, 1)]
    [InlineData(Keys.Back, -1)]
    [InlineData(Keys.PageDown, SpriteTestControls.PageStep)]
    [InlineData(Keys.PageUp, -SpriteTestControls.PageStep)]
    [InlineData(Keys.Left, 0)]
    [InlineData(Keys.Right, 0)]
    public void AKeyAlone_ChoosesASprite_AndDoesNotSteer(Keys key, int step)
    {
        var now = TestSnapshots.WithKeys(key);

        Assert.Equal(step, SpriteTestControls.GetStep(new InputPresses(now, TestSnapshots.Nothing)));
        Assert.Null(SpriteTestControls.ReadHeldDirection(now));
    }

    [Theory]
    [InlineData(Keys.LeftControl, Keys.Up, Direction8.Up)]
    [InlineData(Keys.LeftControl, Keys.Down, Direction8.Down)]
    [InlineData(Keys.LeftControl, Keys.Left, Direction8.Left)]
    [InlineData(Keys.RightControl, Keys.Right, Direction8.Right)]
    public void AnArrowKeyWithCtrl_Steers_AndDoesNotChooseASprite(Keys control, Keys arrow, Direction8 direction)
    {
        var now = TestSnapshots.WithKeys(control, arrow);

        Assert.Equal(direction, SpriteTestControls.ReadHeldDirection(now));
        Assert.Equal(0, SpriteTestControls.GetStep(new InputPresses(now, TestSnapshots.WithKeys(control))));
    }

    [Fact]
    public void LettingGoOfCtrlBeforeTheArrowKey_DoesNotChooseASprite()
    {
        var presses = new InputPresses(TestSnapshots.WithKeys(Keys.Down), TestSnapshots.WithKeys(Keys.LeftControl, Keys.Down));

        Assert.Equal(0, SpriteTestControls.GetStep(presses));
    }

    [Theory]
    [InlineData(Buttons.DPadUp, Direction8.Up)]
    [InlineData(Buttons.DPadDown, Direction8.Down)]
    [InlineData(Buttons.DPadLeft, Direction8.Left)]
    [InlineData(Buttons.DPadRight, Direction8.Right)]
    public void AControllersPad_Steers_AndDoesNotChooseASprite(Buttons button, Direction8 direction)
    {
        var now = TestSnapshots.WithPad(TestPads.WithButton(button), 1);

        Assert.Equal(direction, SpriteTestControls.ReadHeldDirection(now));
        Assert.Equal(0, SpriteTestControls.GetStep(new InputPresses(now, TestSnapshots.Nothing)));
    }

    [Theory]
    [InlineData(0, 1, Direction8.Up)]
    [InlineData(0, -1, Direction8.Down)]
    [InlineData(-1, 0, Direction8.Left)]
    [InlineData(1, 0, Direction8.Right)]
    public void AControllersLeftStick_Steers_AndDoesNotChooseASprite(float x, float y, Direction8 direction)
    {
        var now = TestSnapshots.WithPad(TestPads.Pad(new Vector2(x, y)));

        Assert.Equal(direction, SpriteTestControls.ReadHeldDirection(now));
        Assert.Equal(0, SpriteTestControls.GetStep(new InputPresses(now, TestSnapshots.Nothing)));
    }

    [Theory]
    [InlineData(Buttons.RightShoulder, 1)]
    [InlineData(Buttons.LeftShoulder, -1)]
    [InlineData(Buttons.RightTrigger, SpriteTestControls.PageStep)]
    [InlineData(Buttons.LeftTrigger, -SpriteTestControls.PageStep)]
    public void AControllersShouldersAndTriggers_ChooseASprite(Buttons button, int step)
    {
        var now = TestSnapshots.WithPad(TestPads.WithButton(button));

        Assert.Equal(step, SpriteTestControls.GetStep(new InputPresses(now, TestSnapshots.Nothing)));
    }

    [Fact]
    public void AnythingInUse_CountsAsTouched()
    {
        Assert.False(SpriteTestControls.IsAnyControlTouched(TestSnapshots.Nothing));
        Assert.True(SpriteTestControls.IsAnyControlTouched(TestSnapshots.WithKeys(Keys.LeftControl)));
        Assert.True(SpriteTestControls.IsAnyControlTouched(TestSnapshots.WithPad(TestPads.Pad(new Vector2(1, 0)))));
    }
}
