using Microsoft.Xna.Framework.Input;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Input;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;
using Robotron2084.Tests.Input;
using Robotron2084.Tests.States.Attract;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>
///     The DEVELOPER TOOLS page has an option for each game style's demo and high score table, and one for the EXTENDED table as it
///     celebrates a new high score. Its list scrolls to keep the cursor in sight.
/// </summary>
public sealed class DeveloperToolsStateTests
{
    /// <summary>How tall a line of the small font is, in arcade pixels.</summary>
    private const int SmallTextHeight = 5;

    /// <summary>The place of HIGH SCORE (CLASSIC) in the page's list of options, counting from 0.</summary>
    private const int ClassicHighScoreLine = 7;

    /// <summary>The place of HIGH SCORE (EXTENDED) in the page's list of options, counting from 0.</summary>
    private const int ExtendedHighScoreLine = 8;

    /// <summary>The place of HIGH SCORE (FIREWORKS) in the page's list of options, counting from 0.</summary>
    private const int FireworksHighScoreLine = 9;

    /// <summary>The place of DEMO (SINGLE PLAYER CLASSIC) in the page's list of options, counting from 0.</summary>
    private const int ClassicDemoLine = 5;

    /// <summary>The place of DEMO (TWO PLAYER SIMULTANEOUS, EXTENDED) in the page's list of options, counting from 0.</summary>
    private const int ExtendedDemoLine = 6;

    [Theory]
    [InlineData(ClassicHighScoreLine, TestHighScorePages.ClassicTitle)]
    [InlineData(ExtendedHighScoreLine, TestHighScorePages.ExtendedTitle)]
    public void EachHighScoreOption_OpensItsOwnStylesTable(int line, string title)
    {
        var developerToolsState = CreateDeveloperToolsState();

        var highScoreTableState = Assert.IsType<HighScoreTableState>(developerToolsState.CreateScreen(line));

        Assert.Equal(title, highScoreTableState.Title);
        Assert.Null(highScoreTableState.Background);
    }

    [Theory]
    [InlineData(ClassicDemoLine, GameStyle.Classic, GameMode.OnePlayer)]
    [InlineData(ExtendedDemoLine, GameStyle.Extended, GameMode.TwoPlayerSimultaneous)]
    public void EachDemoOption_OpensItsOwnGame_EveryTime(int line, GameStyle gameStyle, GameMode gameMode)
    {
        var developerToolsState = CreateDeveloperToolsState();

        for (var time = 0; time < 2; time++)
        {
            var demoGameSession = Assert.IsType<AttractState>(developerToolsState.CreateScreen(line)).GetGameSession();

            Assert.Equal(gameStyle, demoGameSession.GameSettings.GameStyle);
            Assert.Equal(gameMode, demoGameSession.GameMode);
        }
    }

    [Fact]
    public void ADemoOption_DoesNotUseUpTheAttractCyclesTurn()
    {
        var gameStateParams = HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), GameStyle.Classic);

        new DeveloperToolsState(gameStateParams).CreateScreen(ClassicDemoLine);

        Assert.Equal(GameStyle.Classic, gameStateParams.DemoGameFactory.Create().GameSettings.GameStyle);
    }

    [Fact]
    public void WhereverTheCursorIs_ItsOptionIsShown_AndTheListIsFull()
    {
        var developerToolsState = CreateDeveloperToolsState();
        var gameStateManager = new GameStateManager(developerToolsState);
        developerToolsState.HandleInput(TestSnapshots.Nothing, gameStateManager);

        for (var press = 0; press < DeveloperToolsState.GetOptionCount(); press++)
        {
            var firstLineShown = developerToolsState.GetFirstLineShown();
            var lastLineShown = firstLineShown + DeveloperToolsState.GetShownOptionCount() - 1;
            Assert.InRange(developerToolsState.Line, firstLineShown, lastLineShown);
            Assert.InRange(lastLineShown, 0, DeveloperToolsState.GetOptionCount() - 1);

            developerToolsState.HandleInput(TestSnapshots.WithKeys(Keys.Down), gameStateManager);
            developerToolsState.HandleInput(TestSnapshots.Nothing, gameStateManager);
        }

        Assert.Equal(0, developerToolsState.Line);
        Assert.Equal(0, developerToolsState.GetFirstLineShown());
    }

    [Fact]
    public void TheLinesUnderTheList_DoNotOverlap_AndTheExitLineFitsOnThePage()
    {
        var lastOptionBottom = DeveloperToolsState.GetOptionRow(DeveloperToolsState.GetShownOptionCount() - 1) + SmallTextHeight;
        var scrollLineBottom = DeveloperToolsState.GetScrollLineRow() + SmallTextHeight;

        Assert.True(DeveloperToolsState.GetScrollLineRow() > lastOptionBottom, "the line that says the list scrolls overlaps the list of options");
        Assert.True(DeveloperToolsState.GetInstructionsRow() > scrollLineBottom, "the instructions overlap the line that says the list scrolls");
        Assert.True(DeveloperToolsState.GetExitRow() + SmallTextHeight <= PageLayout.PageHeight, "the exit line runs off the page");
    }

    [Fact]
    public void TheFireworksOption_OpensTheExtendedTable_CelebratingWithFireworks()
    {
        var developerToolsState = CreateDeveloperToolsState();

        var highScoreTableState = Assert.IsType<HighScoreTableState>(developerToolsState.CreateScreen(FireworksHighScoreLine));

        Assert.Equal(TestHighScorePages.ExtendedTitle, highScoreTableState.Title);
        Assert.IsType<Fireworks>(highScoreTableState.Background);
    }

    [Fact]
    public void TheFirstOption_OpensTheScreenTheProgramStartsOn()
    {
        // The screen measures its text as it opens, so it needs sprites that are there, though none are drawn.
        var gameStateParams = new GameStateParams(new TextureSet(new DistinctTextureSource()), TestHighScorePages.Create(),
            ControlSettings.CreateDefaults(), new FakeInputSource(), GameSettings.CreateFactoryDefaults(), new Random(1),
            TimeProvider.System, new DemoGameFactory(new Random(1)));

        Assert.IsType<NotAiSlopState>(new DeveloperToolsState(gameStateParams).CreateScreen(0));
    }

    /// <summary>Makes the page over high score tables that celebrate with fireworks, as the EXTENDED page does.</summary>
    private static DeveloperToolsState CreateDeveloperToolsState()
    {
        var highScorePages = TestHighScorePages.Create(random => new Fireworks(random, FireworksParams.WholeScreen));
        return new DeveloperToolsState(HighScorePagesTests.CreateGameStateParams(highScorePages, GameStyle.Classic));
    }
}
