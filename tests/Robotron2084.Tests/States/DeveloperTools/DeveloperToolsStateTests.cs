using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Input;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>
///     The DEVELOPER TOOLS page has an option for each game style's high score table, and one for the EXTENDED table as it
///     celebrates a new high score.
/// </summary>
public sealed class DeveloperToolsStateTests
{
    /// <summary>How tall a line of the small font is, in port pixels: five arcade pixels.</summary>
    private const int SmallTextHeight = 10;

    /// <summary>The place of HIGH SCORE (CLASSIC) in the page's list of options, counting from 0.</summary>
    private const int ClassicHighScoreLine = 6;

    /// <summary>The place of HIGH SCORE (EXTENDED) in the page's list of options, counting from 0.</summary>
    private const int ExtendedHighScoreLine = 7;

    /// <summary>The place of HIGH SCORE (FIREWORKS) in the page's list of options, counting from 0.</summary>
    private const int FireworksHighScoreLine = 8;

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

    [Fact]
    public void TheInstructions_StartBelowTheLastOption_AndTheExitLineFitsOnTheScreen()
    {
        var lastOptionBottom = DeveloperToolsState.GetOptionRow(DeveloperToolsState.GetOptionCount() - 1) + SmallTextHeight;

        Assert.True(DeveloperToolsState.GetInstructionsRow() > lastOptionBottom, "the instructions overlap the list of options");
        Assert.True(DeveloperToolsState.GetExitRow() + SmallTextHeight <= ScreenSize.Height, "the exit line runs off the screen");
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
            TimeProvider.System);

        Assert.IsType<NotAiSlopState>(new DeveloperToolsState(gameStateParams).CreateScreen(0));
    }

    /// <summary>Makes the page over high score tables that celebrate with fireworks, as the EXTENDED page does.</summary>
    private static DeveloperToolsState CreateDeveloperToolsState()
    {
        var highScorePages = TestHighScorePages.Create(random => new Fireworks(random, FireworksParams.WholeScreen));
        return new DeveloperToolsState(HighScorePagesTests.CreateGameStateParams(highScorePages, GameStyle.Classic));
    }
}
