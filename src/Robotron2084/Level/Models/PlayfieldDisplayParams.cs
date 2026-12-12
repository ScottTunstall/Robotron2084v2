using Microsoft.Xna.Framework;
using Robotron2084.Palette;

namespace Robotron2084.Level.Models;

/// <summary>How a playfield is laid out and coloured: where its wall is, and the colours the wall and the sprites are drawn in.</summary>
/// <param name="InnerBounds">The inside of the wall, in port pixels.</param>
/// <param name="WallColourCycle">The wall's colours when no live palette is given.</param>
/// <param name="GamePalette">The live palette, or null in a test.</param>
public sealed record PlayfieldDisplayParams(Rectangle InnerBounds, WallColourCycle WallColourCycle, GamePalette? GamePalette = null);
