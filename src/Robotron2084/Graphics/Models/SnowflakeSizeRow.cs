using Microsoft.Xna.Framework;

namespace Robotron2084.Graphics.Models;

/// <summary>One size of snowflake: how big it is, how many there are, how fast they fall, their shade, and whether they are behind the logos. Port only.</summary>
/// <param name="SizeArcadePixels">How wide and tall the sprite is drawn, in arcade pixels.</param>
/// <param name="FlakeCount">How many flakes of this size are in the snowstorm.</param>
/// <param name="MinFallSpeed">The slowest a flake of this size falls, in 256ths of an arcade pixel a tick.</param>
/// <param name="MaxFallSpeed">The fastest a flake of this size falls, in 256ths of an arcade pixel a tick.</param>
/// <param name="Shade">The shade of white or grey of flakes of this size: the colour their sprite's own white is multiplied by.</param>
/// <param name="IsBehindLogos">True when flakes of this size fall behind the page's logos, false when in front of them.</param>
public readonly record struct SnowflakeSizeRow(int SizeArcadePixels, int FlakeCount, int MinFallSpeed, int MaxFallSpeed, Color Shade, bool IsBehindLogos);
