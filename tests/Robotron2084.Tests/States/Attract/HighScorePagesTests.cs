using Robotron2084.Input;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.States.Attract;
using Robotron2084.States.Attract.Models;
using Robotron2084.States.Models;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>There is one high score table for each game style, each kept apart, and the attract cycle shows them in turn.</summary>
public sealed class HighScorePagesTests
{
    [Fact]
    public void AGameStyleWithNoTable_IsRefused()
    {
        var classicOnly = new Dictionary<GameStyle, HighScorePageParams>
        {
            [GameStyle.Classic] = new(new HighScoreStore(Path.Combine(Path.GetTempPath(), "unused.json")), null)
        };

        Assert.Throws<ArgumentException>(() => new HighScorePages(classicOnly));
    }

    [Fact]
    public void AnEmptyTitle_IsRefused()
    {
        var highScoreStore = new HighScoreStore(Path.Combine(Path.GetTempPath(), "unused.json"));

        Assert.Throws<ArgumentException>(() => new HighScorePageParams(highScoreStore, string.Empty));
    }

    [Fact]
    public void TheAttractCycle_ShowsTheClassicTableAndThenTheExtendedTable()
    {
        var gameStateParams = TestGameStateParams.Create();

        var classicPage = Assert.IsType<HighScoreTableState>(AttractNavigation.CreateHighScoreTables(gameStateParams));
        var extendedPage = Assert.IsType<HighScoreTableState>(classicPage.CreateNextScreen());

        Assert.Equal(TestHighScorePages.ClassicTitle, classicPage.Title);
        Assert.Equal(TestHighScorePages.ExtendedTitle, extendedPage.Title);
    }

    [Fact]
    public void TheDefaultTables_AreTitledForTheirStyles_AndKeptInSeparateFiles()
    {
        var highScorePages = HighScorePages.CreateDefault();

        Assert.Equal("CLASSIC MODE", highScorePages.Get(GameStyle.Classic).Title);
        Assert.Equal("EXTENDED MODE", highScorePages.Get(GameStyle.Extended).Title);
        Assert.Equal([highScorePages.Get(GameStyle.Classic), highScorePages.Get(GameStyle.Extended)], highScorePages.All);
        Assert.Equal("highscores.json", Path.GetFileName(highScorePages.Get(GameStyle.Classic).HighScoreStore.FilePath));
        Assert.Equal("highscores-extended.json", Path.GetFileName(highScorePages.Get(GameStyle.Extended).HighScoreStore.FilePath));
    }

    [Fact]
    public void TheTwoTables_AreKeptApart()
    {
        var highScorePages = TestHighScorePages.Create();
        var classicStore = highScorePages.Get(GameStyle.Classic).HighScoreStore;
        var extendedStore = highScorePages.Get(GameStyle.Extended).HighScoreStore;
        var extendedTable = extendedStore.Load();

        extendedTable.Submit(500_000, "ABC");
        extendedStore.Save(extendedTable);

        Assert.Equal(500_000, extendedStore.Load().TopScoreEntry.Score);
        Assert.Equal(HighScoreTable.FactoryTopScoreEntry, classicStore.Load().TopScoreEntry);
    }

    /// <summary>Makes what a game state is given, with its own tables and the game style chosen.</summary>
    internal static GameStateParams CreateGameStateParams(HighScorePages highScorePages, GameStyle gameStyle)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return new GameStateParams(TestTextures.SharedTextureSet, highScorePages, ControlSettings.CreateDefaults(), new FakeInputSource(),
            gameSettings, new Random(1));
    }
}
