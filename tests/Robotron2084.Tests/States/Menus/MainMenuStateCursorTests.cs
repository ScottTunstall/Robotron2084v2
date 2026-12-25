using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Menus;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>On the menu page, player 1 runs to whichever row is selected. Port only.</summary>
public sealed class MainMenuStateCursorTests
{
    /// <summary>More ticks than he needs to get from any row to any other.</summary>
    private const int TicksToArrive = 90;

    [Theory]
    [InlineData(new[] { 1 }, 1)]
    [InlineData(new[] { 1, -1 }, 0)]
    [InlineData(new[] { 1, 1, 1 }, 3)]
    [InlineData(new[] { -1 }, 4)]
    public void HeRunsToTheSelectedRow(int[] steps, int expectedLine)
    {
        var menu = new MainMenuState(HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), GameStyle.Classic));
        var gameStateManager = new GameStateManager(menu);
        Assert.Equal(MainMenuState.GetRowY(0), menu.PlayerMenuCursor.Y);

        foreach (var step in steps)
            menu.MoveCursor(step);

        Assert.Equal(expectedLine, menu.Line);
        for (var tick = 0; tick < TicksToArrive; tick++)
            menu.Update(new GameTime(), gameStateManager);

        Assert.Equal(MainMenuState.GetRowY(expectedLine), menu.PlayerMenuCursor.Y);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(29, true)]
    public void HeTapsHisFoot_OnceThePageHasBeenLeftAloneForFiveSeconds(int seconds, bool isTapping)
    {
        var menu = new MainMenuState(HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), GameStyle.Classic));
        var gameStateManager = new GameStateManager(menu);

        for (var second = 0; second < seconds; second++)
            menu.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)), gameStateManager);

        Assert.Equal(isTapping, menu.PlayerMenuCursor.IsTapping);
    }

    [Theory]
    [InlineData(0f, 1f, true)]
    [InlineData(0f, -1f, true)]
    [InlineData(0f, 0f, false)]
    [InlineData(1f, 1f, false)]
    public void PushingAStickUpOrDown_CountsAsUsingThePage(float previousStickY, float stickY, bool isPushed)
    {
        Assert.Equal(isPushed, MainMenuState.WasStickPushed(CreateGamePadState(stickY), CreateGamePadState(previousStickY)));
    }

    private static GamePadState CreateGamePadState(float stickY)
    {
        return new GamePadState(new Vector2(0f, stickY), Vector2.Zero, 0f, 0f, []);
    }
}
