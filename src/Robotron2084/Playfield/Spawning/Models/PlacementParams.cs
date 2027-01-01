using Microsoft.Xna.Framework;

namespace Robotron2084.Playfield.Spawning.Models;

/// <summary>What a place must be like for something to start a wave there.</summary>
/// <param name="Width">How wide the thing is, in port pixels.</param>
/// <param name="Height">How tall the thing is, in port pixels.</param>
/// <param name="PlayerClearArea">The box around each player to keep out of.</param>
/// <param name="IsAcceptable">A further test of the thing's box; null when there is none.</param>
internal readonly record struct PlacementParams(int Width, int Height, PlayerClearArea PlayerClearArea, Func<Rectangle, bool>? IsAcceptable);
