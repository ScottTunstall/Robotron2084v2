using Robotron2084.Graphics;
using Robotron2084.Persistence;

namespace Robotron2084.States.Attract.Models;

/// <summary>
///     What one high score table's page is made from: where the table is kept, the title over its frame, and what moves
///     behind it, if anything, when it celebrates a new high score.
/// </summary>
public sealed record HighScorePageParams
{
    /// <summary>Makes what one high score table's page is made from.</summary>
    /// <param name="highScoreStore">Where the table is kept.</param>
    /// <param name="title">The title drawn above the page's frame, or null for none.</param>
    /// <param name="createCelebrationBackground">
    ///     Makes what moves behind the page when it celebrates — when it follows a game that put a score into the table —
    ///     from the game's random numbers, each time such a page opens; null for nothing.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="highScoreStore" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="title" /> is empty.</exception>
    public HighScorePageParams(HighScoreStore highScoreStore, string? title, Func<Random, IPageBackground>? createCelebrationBackground = null)
    {
        ArgumentNullException.ThrowIfNull(highScoreStore);
        if (title is { Length: 0 })
            throw new ArgumentException("A title must have words in it; pass null for no title.", nameof(title));

        HighScoreStore = highScoreStore;
        Title = title;
        CreateCelebrationBackground = createCelebrationBackground;
    }

    /// <summary>
    ///     Makes what moves behind the page when it celebrates — when it follows a game that put a score into the table —
    ///     from the game's random numbers; null for nothing.
    /// </summary>
    public Func<Random, IPageBackground>? CreateCelebrationBackground { get; }

    /// <summary>Where the table is kept.</summary>
    public HighScoreStore HighScoreStore { get; }

    /// <summary>The title drawn above the page's frame, or null for none.</summary>
    public string? Title { get; }
}
