using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Score.Models;
using Robotron2084.States.ScoreEntry;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States.ScoreEntry;

/// <summary>A game's scores go into the high score table of the game style it was played in, and no other.</summary>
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
        Assert.Equal(HighScoreTable.FactoryTopScoreEntry, highScorePages.Get(otherStyle).HighScoreStore.Load().TopScoreEntry);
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
}
