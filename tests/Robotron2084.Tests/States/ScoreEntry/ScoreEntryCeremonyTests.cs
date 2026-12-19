using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.ScoreEntry;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.ScoreEntry;

/// <summary>
///     A game's scores go into the high score table of the game style it was played in, and no other, and its page
///     celebrates only when a score went in.
/// </summary>
public sealed class ScoreEntryCeremonyTests
{
    [Theory]
    [InlineData(GameStyle.Classic, GameStyle.Extended)]
    [InlineData(GameStyle.Extended, GameStyle.Classic)]
    public void AScore_GoesIntoItsOwnStylesTableOnly(GameStyle playedStyle, GameStyle otherStyle)
    {
        var highScorePages = TestHighScorePages.Create();
        var gameStateParams = HighScorePagesTests.CreateGameStateParams(highScorePages, playedStyle);
        var score = new FinalScore(1, 500_000);
        var scoreEntryCeremony = new ScoreEntryCeremony(gameStateParams, [score]);

        scoreEntryCeremony.Submit(score, "ABC");

        Assert.Equal(500_000, highScorePages.Get(playedStyle).HighScoreStore.Load().TopScoreEntry.Score);
        Assert.Equal(TestHighScorePages.GetFactoryTopScoreEntry(otherStyle), highScorePages.Get(otherStyle).HighScoreStore.Load().TopScoreEntry);
    }

    [Fact]
    public void AfterAScoreGoesIn_TheTableCelebrates()
    {
        var gameStateParams = HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(_ => new FakePageBackground()), GameStyle.Extended);
        var score = new FinalScore(1, 500_000);
        var scoreEntryCeremony = new ScoreEntryCeremony(gameStateParams, [score]);

        Assert.IsType<InitialsEntryState>(scoreEntryCeremony.NextScreen());
        scoreEntryCeremony.Submit(score, "ABC");
        var tablePage = Assert.IsType<HighScoreTableState>(scoreEntryCeremony.NextScreen());

        Assert.IsType<FakePageBackground>(tablePage.Background);
    }

    [Fact]
    public void WhenNoScoreGoesIn_TheTableDoesNotCelebrate()
    {
        var gameStateParams = HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(_ => new FakePageBackground()), GameStyle.Extended);
        var scoreEntryCeremony = new ScoreEntryCeremony(gameStateParams, [new FinalScore(1, 0)]);

        var tablePage = Assert.IsType<HighScoreTableState>(scoreEntryCeremony.NextScreen());

        Assert.Null(tablePage.Background);
    }

    [Fact]
    public void BeatsTopScore_ComparesWithItsOwnStylesTable()
    {
        var highScorePages = TestHighScorePages.Create();
        var extendedStore = highScorePages.Get(GameStyle.Extended).HighScoreStore;
        var extendedTable = extendedStore.Load();
        extendedTable.Submit(500_000, "ABC");
        extendedStore.Save(extendedTable);
        var score = new FinalScore(1, 200_000);

        var classicCeremony = new ScoreEntryCeremony(HighScorePagesTests.CreateGameStateParams(highScorePages, GameStyle.Classic), [score]);
        var extendedCeremony = new ScoreEntryCeremony(HighScorePagesTests.CreateGameStateParams(highScorePages, GameStyle.Extended), [score]);

        Assert.True(classicCeremony.BeatsTopScore(score));
        Assert.False(extendedCeremony.BeatsTopScore(score));
    }

    /// <summary>A page background that does nothing, so a test can see whether a page has one.</summary>
    private sealed class FakePageBackground : IPageBackground
    {
        public void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
        {
        }

        public void Update()
        {
        }
    }
}
