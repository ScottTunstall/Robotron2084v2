using Robotron2084.Core.Models;

namespace Robotron2084.Core.Extensions;

/// <summary>
///     <see cref="Direction8" /> conversions, all pure integer math: the 8 nonzero
///     sign combinations of a delta (Math.Sign per axis) exhaust the 8 compass
///     directions exactly, so no trigonometry is ever needed.
/// </summary>
public static class Direction8Extensions
{
    /// <summary>
    ///     Maps a delta to the compass direction of its per-axis signs;
    ///     <see langword="null" /> for the zero delta.
    /// </summary>
    public static Direction8? CreateFromDelta(IntVector2 delta)
    {
        if (delta == IntVector2.Zero)
            return null;

        var dx = Math.Sign(delta.X);
        var dy = Math.Sign(delta.Y);

        return (dx, dy) switch
        {
            (0, DirectionSigns.Up) => Direction8.Up,
            (DirectionSigns.Right, DirectionSigns.Up) => Direction8.UpRight,
            (DirectionSigns.Right, 0) => Direction8.Right,
            (DirectionSigns.Right, DirectionSigns.Down) => Direction8.DownRight,
            (0, DirectionSigns.Down) => Direction8.Down,
            (DirectionSigns.Left, DirectionSigns.Down) => Direction8.DownLeft,
            (DirectionSigns.Left, 0) => Direction8.Left,
            (DirectionSigns.Left, DirectionSigns.Up) => Direction8.UpLeft,
            _ => null
        };
    }

    /// <summary>The direction 4 steps around the ring (Up&lt;-&gt;Down, UpRight&lt;-&gt;DownLeft, ...).</summary>
    public static Direction8 GetOpposite(this Direction8 direction)
    {
        return (Direction8)(((int)direction + 4) % 8);
    }

    /// <summary>
    ///     The (-1/0/1, -1/0/1) unit vector, NOT normalized: diagonal movement is
    ///     the same per-axis speed as cardinal movement (deliberate — matches
    ///     original arcade behaviour).
    /// </summary>
    public static IntVector2 ToIntVector(this Direction8 direction)
    {
        return direction switch
        {
            Direction8.Up => new IntVector2(0, DirectionSigns.Up),
            Direction8.UpRight => new IntVector2(DirectionSigns.Right, DirectionSigns.Up),
            Direction8.Right => new IntVector2(DirectionSigns.Right, 0),
            Direction8.DownRight => new IntVector2(DirectionSigns.Right, DirectionSigns.Down),
            Direction8.Down => new IntVector2(0, DirectionSigns.Down),
            Direction8.DownLeft => new IntVector2(DirectionSigns.Left, DirectionSigns.Down),
            Direction8.Left => new IntVector2(DirectionSigns.Left, 0),
            Direction8.UpLeft => new IntVector2(DirectionSigns.Left, DirectionSigns.Up),
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Not one of the eight directions.")
        };
    }
}
