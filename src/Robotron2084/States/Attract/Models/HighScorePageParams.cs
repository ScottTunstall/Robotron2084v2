using Robotron2084.Persistence;

namespace Robotron2084.States.Attract.Models;

/// <summary>What one high score table's page is made from: where the table is kept, and the title over its frame.</summary>
public sealed record HighScorePageParams
{
    /// <summary>Makes what one high score table's page is made from.</summary>
    /// <param name="highScoreStore">Where the table is kept.</param>
    /// <param name="title">The title drawn above the page's frame, or null for none.</param>
    /// <exception cref="ArgumentNullException"><paramref name="highScoreStore" /> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="title" /> is empty.</exception>
    public HighScorePageParams(HighScoreStore highScoreStore, string? title)
    {
        ArgumentNullException.ThrowIfNull(highScoreStore);
        if (title is { Length: 0 })
            throw new ArgumentException("A title must have words in it; pass null for no title.", nameof(title));

        HighScoreStore = highScoreStore;
        Title = title;
    }

    /// <summary>Where the table is kept.</summary>
    public HighScoreStore HighScoreStore { get; }

    /// <summary>The title drawn above the page's frame, or null for none.</summary>
    public string? Title { get; }
}
