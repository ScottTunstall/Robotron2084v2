using Microsoft.Xna.Framework;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;

namespace Robotron2084.Playfield.LastLifeLost;

/// <summary>
///     Picks which way a robot or a family member runs off the screen when the last life of an EXTENDED game played one player at a time is
///     lost (port only).
/// </summary>
/// <remarks>
///     The playfield is cut into three columns and three rows, and the runner goes out through the edges nearest the
///     part its middle is in: out through the corner from a corner part, straight out through the side from the middle
///     of a side, and out through the nearest side from the middle part. So the runners scatter in eight ways.
/// </remarks>
public static class RunOffWay
{
    /// <summary>The number of columns, and of rows, the playfield is cut into.</summary>
    private const int Parts = 3;

    /// <summary>Picks the way a runner runs off.</summary>
    /// <param name="runnerBounds">The box the runner takes up.</param>
    /// <param name="playfieldBounds">The playfield inside the wall.</param>
    /// <returns>The way to run.</returns>
    public static Direction8 Get(Rectangle runnerBounds, Rectangle playfieldBounds)
    {
        var middle = runnerBounds.Center;
        var signX = GetSign(middle.X - playfieldBounds.X, playfieldBounds.Width);
        var signY = GetSign(middle.Y - playfieldBounds.Y, playfieldBounds.Height);
        if (signX != 0 || signY != 0)
            return Direction8Extensions.CreateFromDelta(new IntVector2(signX, signY))!.Value;

        return GetNearestSide(middle, playfieldBounds);
    }

    /// <summary>Gets the way out through the side of the playfield nearest a point. A tie goes to the left, then the right, then the top.</summary>
    /// <param name="point">The point.</param>
    /// <param name="playfieldBounds">The playfield inside the wall.</param>
    private static Direction8 GetNearestSide(Point point, Rectangle playfieldBounds)
    {
        (int Distance, Direction8 Way)[] sides =
        [
            (point.X - playfieldBounds.Left, Direction8.Left),
            (playfieldBounds.Right - point.X, Direction8.Right),
            (point.Y - playfieldBounds.Top, Direction8.Up),
            (playfieldBounds.Bottom - point.Y, Direction8.Down)
        ];
        
        var nearest = sides[0];
        foreach (var side in sides)
            if (side.Distance < nearest.Distance)
                nearest = side;

        return nearest.Way;
    }

    /// <summary>Says which third of a span a distance into it falls in, as the way out: -1 for the first, 0 for the middle, 1 for the last.</summary>
    /// <param name="distance">How far into the span the point is.</param>
    /// <param name="span">How long the span is.</param>
    private static int GetSign(int distance, int span)
    {
        var part = Math.Clamp(distance * Parts / span, 0, Parts - 1);
        return part - 1;
    }
}
