using Robotron2084.Graphics;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.Attract.Models;

namespace Robotron2084.Tests;

/// <summary>
///     Builds high score tables a test can use: one for each game style, each kept in its own file in a new folder under
///     the temporary folder, so that no test reads or writes the player's own tables.
/// </summary>
internal static class TestHighScorePages
{
    /// <summary>The title the CLASSIC table's page is given, as the game's own tables give it.</summary>
    public const string ClassicTitle = "CLASSIC MODE";

    /// <summary>The title the EXTENDED table's page is given, as the game's own tables give it.</summary>
    public const string ExtendedTitle = "EXTENDED MODE";

    /// <summary>The top entry the EXTENDED table starts with, as the game's own tables give it.</summary>
    public static readonly TopScoreEntry ExtendedFactoryTopScoreEntry = new("SCOTTY T", HighScoreTable.FactoryTopScoreEntry.Score);

    /// <summary>Gets the top entry a game style's table starts with, as the game's own tables give it.</summary>
    public static TopScoreEntry GetFactoryTopScoreEntry(GameStyle gameStyle)
    {
        return gameStyle == GameStyle.Extended ? ExtendedFactoryTopScoreEntry : HighScoreTable.FactoryTopScoreEntry;
    }

    /// <summary>Makes the tables, in a new folder that nothing has written to yet.</summary>
    /// <param name="createCelebrationBackground">What both pages show behind them when they celebrate; null for nothing.</param>
    public static HighScorePages Create(Func<Random, IPageBackground>? createCelebrationBackground = null)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"robotron-highscores-{Guid.NewGuid():N}");
        return new HighScorePages(new Dictionary<GameStyle, HighScorePageParams>
        {
            [GameStyle.Classic] = new(new HighScoreStore(Path.Combine(folder, "classic.json"), HighScoreTable.FactoryTopScoreEntry), ClassicTitle,
                createCelebrationBackground),
            [GameStyle.Extended] = new(new HighScoreStore(Path.Combine(folder, "extended.json"), ExtendedFactoryTopScoreEntry), ExtendedTitle,
                createCelebrationBackground)
        });
    }
}
