using Microsoft.Xna.Framework.Input;
using Robotron2084.Graphics;
using Robotron2084.States;
using Robotron2084.States.NotAiSlop;
using Robotron2084.States.NotAiSlop.Models;
using Robotron2084.Tests.Input;
using Xunit;

namespace Robotron2084.Tests.States.NotAiSlop;

/// <summary>The NOT AI SLOP screen moves on as soon as anything but Escape is pressed, and never by itself. It has snow in December. Port only.</summary>
public sealed class NotAiSlopStateTests
{
    /// <summary>Many more ticks than the brain takes to put the letter down.</summary>
    private const int ManyTicks = 5000;

    private readonly GameStateManager _gameStateManager;
    private readonly FakeClosableGameState _nextScreen = new();
    private readonly NotAiSlopScene _scene = new(new NotAiSlopTextSizes(200, 214, 120, 130, 90, 150));
    private readonly NotAiSlopState _notAiSlopState;

    /// <summary>Starts each test on the screen.</summary>
    public NotAiSlopStateTests()
    {
        _notAiSlopState = new NotAiSlopState(TestGameStateParams.Create(), () => _nextScreen, _scene);
        _gameStateManager = new GameStateManager(_notAiSlopState);
    }

    [Fact]
    public void LeftAlone_ItStays()
    {
        for (var tick = 0; tick < ManyTicks; tick++)
            Advance();

        Assert.Equal(NotAiSlopPhase.StandingStill, _scene.Phase);
        Assert.Same(_notAiSlopState, _gameStateManager.CurrentGameState);
    }

    [Fact]
    public void Escape_DoesNotMoveItOn()
    {
        Advance();

        Advance(new KeyboardState(Keys.Escape));

        Assert.Same(_notAiSlopState, _gameStateManager.CurrentGameState);
    }

    [Fact]
    public void AKey_MovesOnAtOnce()
    {
        Advance();

        Advance(new KeyboardState(Keys.Space));

        Assert.Same(_nextScreen, _gameStateManager.CurrentGameState);
    }

    [Fact]
    public void AGamePadButton_MovesOnAtOnce()
    {
        Advance();

        Advance(gamePadState: TestPads.WithButton(Buttons.X));

        Assert.Same(_nextScreen, _gameStateManager.CurrentGameState);
    }

    [Fact]
    public void TheKeyThatOpenedIt_DoesNotMoveItOn()
    {
        Advance(new KeyboardState(Keys.Enter));
        Advance(new KeyboardState(Keys.Enter));

        Assert.Same(_notAiSlopState, _gameStateManager.CurrentGameState);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(11, false)]
    [InlineData(12, true)]
    public void ItSnows_InDecemberOnly(int month, bool isSnowing)
    {
        var gameStateParams = TestGameStateParams.Create(new TextureSet(new DistinctTextureSource()), month);

        var notAiSlopState = new NotAiSlopState(gameStateParams, () => _nextScreen, _scene);

        Assert.Equal(isSnowing, notAiSlopState.IsSnowing());
    }

    /// <summary>Lets a tick pass, with some keys down and one gamepad in use.</summary>
    private void Advance(KeyboardState keyboardState = default, GamePadState gamePadState = default)
    {
        _notAiSlopState.Advance(keyboardState, [gamePadState], _gameStateManager);
    }
}
