using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>The DEVELOPER TOOLS page has an option for each game style's high score table.</summary>
public sealed class DeveloperToolsStateTests
{
    /// <summary>The place of HIGH SCORE (CLASSIC) in the page's list of options, counting from 0.</summary>
    private const int ClassicHighScoreLine = 5;

    /// <summary>The place of HIGH SCORE (EXTENDED) in the page's list of options, counting from 0.</summary>
    private const int ExtendedHighScoreLine = 6;

    [Theory]
    [InlineData(ClassicHighScoreLine, TestHighScorePages.ClassicTitle)]
    [InlineData(ExtendedHighScoreLine, TestHighScorePages.ExtendedTitle)]
    public void EachHighScoreOption_OpensItsOwnStylesTable(int line, string title)
    {
        var developerToolsState = new DeveloperToolsState(TestGameStateParams.Create());

        var highScoreTableState = Assert.IsType<HighScoreTableState>(developerToolsState.CreateScreen(line));

        Assert.Equal(title, highScoreTableState.Title);
    }
}
