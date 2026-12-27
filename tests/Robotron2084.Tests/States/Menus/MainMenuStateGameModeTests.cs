using Robotron2084.Session.Models;
using Robotron2084.States.Menus;
using Robotron2084.States.Menus.Models;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>The menu page only offers the games the game style has. Port only.</summary>
public sealed class MainMenuStateGameModeTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void InClassic_LeftAndRightNeverReachTwoPlayerSimultaneous(int step)
    {
        var menu = CreateMenu(GameStyle.Classic);
        SelectPlayerMode(menu);

        menu.ChangeValue(step);
        Assert.Equal(GameMode.TwoPlayerAlternate, menu.GameMode);

        menu.ChangeValue(step);
        Assert.Equal(GameMode.OnePlayer, menu.GameMode);
    }

    [Fact]
    public void InExtended_RightStepsThroughAllThreeGames()
    {
        var menu = CreateMenu(GameStyle.Extended);
        SelectPlayerMode(menu);
        List<GameMode> gameModes = [];

        for (var press = 0; press < 3; press++)
        {
            menu.ChangeValue(1);
            gameModes.Add(menu.GameMode);
        }

        Assert.Equal([GameMode.TwoPlayerAlternate, GameMode.TwoPlayerSimultaneous, GameMode.OnePlayer], gameModes);
    }

    [Fact]
    public void TheGameStyle_IsAboveThePlayerModeItDecides_AndIsSelectedFirst()
    {
        var menu = CreateMenu(GameStyle.Classic);
        Assert.Equal(MainMenuLine.GameStyle, menu.GetSelectedLine());

        menu.MoveCursor(1);

        Assert.Equal(MainMenuLine.StartGame, menu.GetSelectedLine());
    }

    /// <summary>Moves the cursor to the PLAYER MODE row. On the row above it, LEFT and RIGHT would save a new game style in the player's own settings file.</summary>
    internal static void SelectPlayerMode(MainMenuState menu)
    {
        while (menu.GetSelectedLine() != MainMenuLine.StartGame)
            menu.MoveCursor(1);
    }

    private static MainMenuState CreateMenu(GameStyle gameStyle)
    {
        return new MainMenuState(HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), gameStyle));
    }
}
