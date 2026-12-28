using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Input;
using Xunit;

namespace Robotron2084.Tests.Input;

/// <summary>Any key but Escape, and any button, trigger or stick of any gamepad, counts as a press. Port only.</summary>
public sealed class AnyInputDetectorTests
{
    /// <summary>More gamepads than the game is played with.</summary>
    private const int GamePadCount = 4;

    private readonly AnyInputDetector _anyInputDetector = new();

    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Q)]
    public void AnyKey_IsAPress_OnceUntilItIsLetGo(Keys key)
    {
        Assert.False(Advance());

        Assert.True(Advance(new KeyboardState(key)));
        Assert.False(Advance(new KeyboardState(key)));
        Assert.False(Advance());
        Assert.True(Advance(new KeyboardState(key)));
    }

    [Fact]
    public void AKeyThatIsAlreadyDown_IsNotAPress_ButAnotherIs()
    {
        Assert.False(Advance(new KeyboardState(Keys.Enter)));
        Assert.False(Advance(new KeyboardState(Keys.Enter)));

        Assert.True(Advance(new KeyboardState(Keys.Enter, Keys.A)));
    }

    [Fact]
    public void Escape_IsNotAPress_ButAnotherKeyIsWhileItIsHeld()
    {
        Assert.False(Advance());

        Assert.False(Advance(new KeyboardState(Keys.Escape)));
        Assert.True(Advance(new KeyboardState(Keys.Escape, Keys.A)));
    }

    [Fact]
    public void TheFullScreenKeys_AreNotAPress()
    {
        Assert.False(Advance());

        Assert.False(Advance(new KeyboardState(Keys.LeftAlt)));
        Assert.False(Advance(new KeyboardState(Keys.LeftAlt, Keys.Enter)));
        Assert.False(Advance(new KeyboardState(Keys.Enter)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AButtonOfAnyGamePad_IsAPress(int padIndex)
    {
        Assert.False(Advance());

        Assert.True(Advance(padIndex, TestPads.WithButton(Buttons.Y)));
        Assert.False(Advance(padIndex, TestPads.WithButton(Buttons.Y)));
    }

    [Fact]
    public void ThePad_ATrigger_AndEitherStick_ArePresses()
    {
        GamePadState[] movedPads =
        [
            TestPads.WithButton(Buttons.DPadLeft),
            TestPads.Pad(rightTrigger: 1f),
            TestPads.Pad(leftStick: new Vector2(0.7f, 0.7f)),
            TestPads.Pad(leftStick: new Vector2(-1f, 0f)),
            TestPads.Pad(isRightStick: new Vector2(0f, 1f))
        ];

        Assert.False(Advance());
        foreach (var movedPad in movedPads)
        {
            Assert.True(Advance(0, movedPad));
            Assert.False(Advance());
        }
    }

    /// <summary>Takes a look with nothing touched but some keys.</summary>
    private bool Advance(KeyboardState keyboardState = default)
    {
        return _anyInputDetector.Advance(keyboardState, new GamePadState[GamePadCount]);
    }

    /// <summary>Takes a look with only one gamepad in use.</summary>
    private bool Advance(int padIndex, GamePadState gamePadState)
    {
        var gamePadStates = new GamePadState[GamePadCount];
        gamePadStates[padIndex] = gamePadState;
        return _anyInputDetector.Advance(default, gamePadStates);
    }
}
