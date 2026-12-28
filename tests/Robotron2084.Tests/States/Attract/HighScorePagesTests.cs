using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Robotron2084.Session.Models;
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
            [GameStyle.Classic] = new(new HighScoreStore(Path.Combine(Path.GetTempPath(), "unused.json"), HighScoreTable.FactoryTopScoreEntry), null)
        };

        Assert.Throws<ArgumentException>(() => new HighScorePages(classicOnly));
    }

    [Fact]
    public void ChangingTheDictionaryAfterwards_ChangesNoPage()
    {
        var testPages = TestHighScorePages.Create();
        var pages = new Dictionary<GameStyle, HighScorePageParams>
        {
            [GameStyle.Classic] = testPages.Get(GameStyle.Classic),
            [GameStyle.Extended] = testPages.Get(GameStyle.Extended)
        };
        var highScorePages = new HighScorePages(pages);

        pages.Remove(GameStyle.Extended);
        pages[GameStyle.Classic] = testPages.Get(GameStyle.Extended);

        Assert.Same(testPages.Get(GameStyle.Classic), highScorePages.Get(GameStyle.Classic));
        Assert.Same(testPages.Get(GameStyle.Extended), highScorePages.Get(GameStyle.Extended));
        Assert.Equal([testPages.Get(GameStyle.Classic), testPages.Get(GameStyle.Extended)], highScorePages.All);
    }

    [Fact]
    public void AnEmptyTitle_IsRefused()
    {
        var highScoreStore = new HighScoreStore(Path.Combine(Path.GetTempPath(), "unused.json"), HighScoreTable.FactoryTopScoreEntry);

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

    [Theory]
    [InlineData(GameStyle.Classic)]
    [InlineData(GameStyle.Extended)]
    public void ForADirectStart_EachTableIsKeptInAnotherFile_ButIsOtherwiseTheSame(GameStyle gameStyle)
    {
        var players = HighScorePages.CreateDefault().Get(gameStyle);
        var directStart = HighScorePages.CreateForDirectStart().Get(gameStyle);

        Assert.NotEqual(players.HighScoreStore.FilePath, directStart.HighScoreStore.FilePath);
        Assert.Equal(players.HighScoreStore.FactoryTopScoreEntry, directStart.HighScoreStore.FactoryTopScoreEntry);
        Assert.Equal(players.Title, directStart.Title);
    }

    [Theory]
    [InlineData(GameStyle.Classic, "WILLY ELKTRIX")]
    [InlineData(GameStyle.Extended, "SCOTTY T")]
    public void EachDefaultTable_StartsWithItsOwnTopEntry(GameStyle gameStyle, string topName)
    {
        var highScoreStore = HighScorePages.CreateDefault().Get(gameStyle).HighScoreStore;

        Assert.Equal(new TopScoreEntry(topName, HighScoreTable.FactoryTopScoreEntry.Score), highScoreStore.FactoryTopScoreEntry);
    }

    [Theory]
    [InlineData(GameStyle.Classic)]
    [InlineData(GameStyle.Extended)]
    public void Resetting_PutsEachTableBackOnItsOwnTopEntry(GameStyle gameStyle)
    {
        var highScoreStore = TestHighScorePages.Create().Get(gameStyle).HighScoreStore;
        var highScoreTable = highScoreStore.Load();
        highScoreTable.Submit(500_000, "ABC");
        highScoreStore.Save(highScoreTable);

        highScoreStore.ResetToFactoryScores();

        Assert.Equal(TestHighScorePages.GetFactoryTopScoreEntry(gameStyle), highScoreStore.Load().TopScoreEntry);
    }

    [Fact]
    public void OnlyTheExtendedPage_CelebratesANewHighScoreWithFireworks()
    {
        var highScorePages = HighScorePages.CreateDefault();
        var gameStateParams = TestGameStateParams.Create();
        var testPages = TestHighScorePages.Create();
        var extendedPageParams = new HighScorePageParams(testPages.Get(GameStyle.Extended).HighScoreStore, TestHighScorePages.ExtendedTitle,
            highScorePages.Get(GameStyle.Extended).CreateCelebrationBackground);

        var celebratingClassicPage = new HighScoreTableState(gameStateParams, testPages.Get(GameStyle.Classic), () => null!, isCelebrating: true);
        var celebratingExtendedPage = new HighScoreTableState(gameStateParams, extendedPageParams, () => null!, isCelebrating: true);
        var plainExtendedPage = new HighScoreTableState(gameStateParams, extendedPageParams, () => null!);

        Assert.Null(highScorePages.Get(GameStyle.Classic).CreateCelebrationBackground);
        Assert.Null(celebratingClassicPage.Background);
        Assert.IsType<Fireworks>(celebratingExtendedPage.Background);
        Assert.Null(plainExtendedPage.Background);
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
            gameSettings, new Random(1), TimeProvider.System, new DemoGameFactory(new Random(1)));
    }
}
