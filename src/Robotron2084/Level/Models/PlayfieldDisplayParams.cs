using Microsoft.Xna.Framework;
using Robotron2084.Graphics;
using Robotron2084.Palette;

namespace Robotron2084.Level.Models;

/// <summary>How a playfield is laid out and coloured: where its wall is, and the colours the wall and the sprites are drawn in.</summary>
public sealed record PlayfieldDisplayParams
{
    /// <summary>Makes the parameters for how a playfield looks.</summary>
    /// <param name="innerBounds">The inside of the wall, in port pixels.</param>
    /// <param name="wallColourCycle">The wall's colours when no live palette is given.</param>
    /// <param name="gamePalette">The live palette, or null in a test.</param>
    /// <exception cref="ArgumentNullException"><paramref name="wallColourCycle" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="innerBounds" /> has no width or no height.</exception>
    public PlayfieldDisplayParams(Rectangle innerBounds, WallColourCycle wallColourCycle, GamePalette? gamePalette = null)
    {
        ArgumentNullException.ThrowIfNull(wallColourCycle);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(innerBounds.Width, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(innerBounds.Height, 0);

        InnerBounds = innerBounds;
        WallColourCycle = wallColourCycle;
        GamePalette = gamePalette;
    }

    /// <summary>The inside of the wall, in port pixels.</summary>
    public Rectangle InnerBounds { get; }

    /// <summary>The wall's colours when no live palette is given.</summary>
    public WallColourCycle WallColourCycle { get; }

    /// <summary>The live palette, or null in a test.</summary>
    public GamePalette? GamePalette { get; }
}
