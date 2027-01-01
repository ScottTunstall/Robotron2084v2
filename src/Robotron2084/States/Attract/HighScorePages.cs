using System.Collections.Frozen;
using System.Collections.Immutable;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract.Models;

namespace Robotron2084.States.Attract;

/// <summary>
///     The high score tables, one for each game style: where each is kept and the title over its page. A game's scores go
///     into the table of the style it was played in.
/// </summary>
/// <remarks>
///     This is the only place that ties a game style to its table. The table, its store and its page know nothing of game
///     styles, so neither style's table depends on the other's.
/// </remarks>
public sealed class HighScorePages
{
    /// <summary>The top entry the EXTENDED table starts with: the arcade's factory score under the port author's name.</summary>
    private static readonly TopScoreEntry ExtendedFactoryTopScoreEntry = new("SCOTTY T", HighScoreTable.FactoryTopScoreEntry.Score);

    private readonly FrozenDictionary<GameStyle, HighScorePageParams> _pages;

    /// <summary>Makes the tables from one page for each game style.</summary>
    /// <param name="pages">
    ///     The page for each game style. The tables keep their own copy, so a later change to this dictionary changes nothing.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="pages" /> is null.</exception>
    /// <exception cref="ArgumentException">A game style has no page.</exception>
    public HighScorePages(IReadOnlyDictionary<GameStyle, HighScorePageParams> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var ownPages = pages.ToFrozenDictionary();
        var gameStyles = Enum.GetValues<GameStyle>();
        var gameStylesWithoutPages = gameStyles.Where(gameStyle => !ownPages.ContainsKey(gameStyle)).ToList();
        if (gameStylesWithoutPages.Count > 0)
            throw new ArgumentException($"The game style {gameStylesWithoutPages[0]} has no high score table.", nameof(pages));

        _pages = ownPages;
        All = [.. gameStyles.Select(gameStyle => ownPages[gameStyle])];
    }

    /// <summary>The pages in the order the attract cycle shows them: the game styles' own order.</summary>
    public ImmutableArray<HighScorePageParams> All { get; }

    /// <summary>
    ///     Makes the game's own tables: CLASSIC in <c>highscores.json</c> with the title "CLASSIC MODE", starting from the
    ///     arcade's factory top entry, and EXTENDED in <c>highscores-extended.json</c> with the title "EXTENDED MODE",
    ///     starting from <see cref="ExtendedFactoryTopScoreEntry" />, with <see cref="Fireworks" /> behind it when it celebrates a
    ///     new high score (<see cref="CreateExtendedFireworksParams" />).
    /// </summary>
    public static HighScorePages CreateDefault()
    {
        return CreateInFiles("highscores.json", "highscores-extended.json");
    }

    /// <summary>
    ///     Makes the tables for when the program was started straight into a game at a wave (<see cref="Robotron2084.Startup.DirectStartCommandLine" />).
    ///     They are kept in files of their own, so a test game never puts a score among the players'.
    /// </summary>
    public static HighScorePages CreateForDirectStart()
    {
        return CreateInFiles("highscores-direct-start.json", "highscores-extended-direct-start.json");
    }

    /// <summary>Makes the tables, each kept in a file.</summary>
    /// <param name="classicFileName">The CLASSIC table's file, in the port's folder.</param>
    /// <param name="extendedFileName">The EXTENDED table's file, in the port's folder.</param>
    private static HighScorePages CreateInFiles(string classicFileName, string extendedFileName)
    {
        return new HighScorePages(new Dictionary<GameStyle, HighScorePageParams>
        {
            [GameStyle.Classic] = new(new HighScoreStore(AppDataPaths.GetFilePath(classicFileName), HighScoreTable.FactoryTopScoreEntry),
                "CLASSIC MODE"),
            [GameStyle.Extended] = new(new HighScoreStore(AppDataPaths.GetFilePath(extendedFileName), ExtendedFactoryTopScoreEntry),
                "EXTENDED MODE", random => new Fireworks(random, CreateExtendedFireworksParams()))
        });
    }

    /// <summary>
    ///     Where the EXTENDED page's fireworks may go: the shells start one pixel above the bottom edge of the page's hatched
    ///     frame, and nothing is drawn in the frame's band, so its pixels stay as the page draws them.
    /// </summary>
    internal static FireworksParams CreateExtendedFireworksParams()
    {
        return new FireworksParams(HighScoreTableLayout.GetFrameInsideBottomRow(), HighScoreTableLayout.GetFrameBandAreas());
    }

    /// <summary>Gets the page for the table a game style's scores go into.</summary>
    /// <param name="gameStyle">The game style.</param>
    public HighScorePageParams Get(GameStyle gameStyle)
    {
        return _pages[gameStyle];
    }
}
