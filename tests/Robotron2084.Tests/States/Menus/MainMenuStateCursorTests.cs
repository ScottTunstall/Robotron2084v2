using Microsoft.Xna.Framework;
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
    private const int TicksToArrive = 60;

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
}
