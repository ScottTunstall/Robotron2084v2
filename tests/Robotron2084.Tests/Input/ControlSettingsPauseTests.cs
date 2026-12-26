using Microsoft.Xna.Framework.Input;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Xunit;

namespace Robotron2084.Tests.Input;

/// <summary>Escape pauses a game whatever key the player has chosen for PAUSE. Port only.</summary>
public sealed class ControlSettingsPauseTests
{
    [Fact]
    public void EscapeAndTheChosenKeyBothPause_AndNoOtherKeyDoes()
    {
        var controlSettings = ControlSettings.CreateDefaults();

        Assert.True(IsPauseHeld(controlSettings, Keys.Escape));
        Assert.True(IsPauseHeld(controlSettings, Keys.P));
        Assert.False(IsPauseHeld(controlSettings, Keys.O));
    }

    [Fact]
    public void EscapeStillPauses_WhenThePauseLineIsCleared()
    {
        var controlSettings = ControlSettings.CreateDefaults();
        controlSettings.Pause = InputBinding.None;

        Assert.True(IsPauseHeld(controlSettings, Keys.Escape));
        Assert.False(IsPauseHeld(controlSettings, Keys.P));
    }

    private static bool IsPauseHeld(ControlSettings controlSettings, Keys key)
    {
        return controlSettings.IsPauseHeld(new KeyboardState(key), new GamePadState(), new GamePadState());
    }
}
