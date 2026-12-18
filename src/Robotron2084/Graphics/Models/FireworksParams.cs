using Microsoft.Xna.Framework;
using Robotron2084.Tuning;

namespace Robotron2084.Graphics.Models;

/// <summary>
///     Where a fireworks display may go on its page: the row its shells start from, and the areas it never draws in, both
///     in arcade pixels. Port only.
/// </summary>
public sealed record FireworksParams
{
    /// <summary>Makes where a fireworks display may go.</summary>
    /// <param name="launchRow">The row the shells start from, in arcade pixels from the top.</param>
    /// <param name="keepOutAreas">The areas the display never draws in, in arcade pixels: whatever is there stays as it is.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="launchRow" /> is not on the screen.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="keepOutAreas" /> is null.</exception>
    public FireworksParams(int launchRow, IReadOnlyList<Rectangle> keepOutAreas)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(launchRow);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(launchRow, HudLayout.ArcadeScreenHeight);
        ArgumentNullException.ThrowIfNull(keepOutAreas);

        LaunchRow = launchRow;
        KeepOutAreas = [.. keepOutAreas];
    }

    /// <summary>The whole screen: shells start from its bottom row, and there is nowhere to keep out of.</summary>
    public static FireworksParams WholeScreen { get; } = new(HudLayout.ArcadeScreenHeight - 1, []);

    /// <summary>The areas the display never draws in, in arcade pixels.</summary>
    public IReadOnlyList<Rectangle> KeepOutAreas { get; }

    /// <summary>The row the shells start from, in arcade pixels from the top.</summary>
    public int LaunchRow { get; }
}
