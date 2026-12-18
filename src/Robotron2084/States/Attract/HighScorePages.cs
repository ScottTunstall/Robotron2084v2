using Robotron2084.Level.Models;
using Robotron2084.Persistence;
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
    private readonly IReadOnlyDictionary<GameStyle, HighScorePageParams> _pages;

    /// <summary>Makes the tables from one page for each game style.</summary>
    /// <param name="pages">The page for each game style.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pages" /> is null.</exception>
    /// <exception cref="ArgumentException">A game style has no page.</exception>
    public HighScorePages(IReadOnlyDictionary<GameStyle, HighScorePageParams> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        foreach (var gameStyle in Enum.GetValues<GameStyle>())
            if (!pages.ContainsKey(gameStyle))
                throw new ArgumentException($"The game style {gameStyle} has no high score table.", nameof(pages));

        _pages = pages;
    }

    /// <summary>The pages in the order the attract cycle shows them: the game styles' own order.</summary>
    public IReadOnlyList<HighScorePageParams> All => [.. Enum.GetValues<GameStyle>().Select(gameStyle => _pages[gameStyle])];

    /// <summary>
    ///     Makes the game's own tables: CLASSIC in <c>highscores.json</c> with the title "CLASSIC MODE", and EXTENDED in
    ///     <c>highscores-extended.json</c> with the title "EXTENDED MODE".
    /// </summary>
    public static HighScorePages CreateDefault()
    {
        return new HighScorePages(new Dictionary<GameStyle, HighScorePageParams>
        {
            [GameStyle.Classic] = new(new HighScoreStore(AppDataPaths.GetFilePath("highscores.json")), "CLASSIC MODE"),
            [GameStyle.Extended] = new(new HighScoreStore(AppDataPaths.GetFilePath("highscores-extended.json")), "EXTENDED MODE")
        });
    }

    /// <summary>Gets the page for the table a game style's scores go into.</summary>
    /// <param name="gameStyle">The game style.</param>
    public HighScorePageParams Get(GameStyle gameStyle)
    {
        return _pages[gameStyle];
    }
}
