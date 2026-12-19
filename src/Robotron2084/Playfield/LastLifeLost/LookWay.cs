using Microsoft.Xna.Framework;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;

namespace Robotron2084.Playfield.LastLifeLost;

/// <summary>
///     Picks which way a robot or a family member looks to see the dead player when the last life of an EXTENDED game
///     played one player at a time is lost (port only): the nearest of the eight ways to the line from it to the body.
/// </summary>
public static class LookWay
{
    /// <summary>
    ///     How many times longer one side of the line must be than the other for the look to be straight along it rather
    ///     than slanting, as a fraction: 12 / 5 is 2.4, near 2.414, the slope of a line halfway between straight and slanting.
    /// </summary>
    private const int StraightRatioNumerator = 12;

    /// <summary>The bottom of <see cref="StraightRatioNumerator" />'s fraction.</summary>
    private const int StraightRatioDenominator = 5;

    /// <summary>Picks the way to look from one point to another. A point looking at itself looks down, out of the screen.</summary>
    /// <param name="from">Where the looker's middle is.</param>
    /// <param name="to">What it looks at.</param>
    /// <returns>The way to look.</returns>
    public static Direction8 Get(Point from, Point to)
    {
        var deltaX = to.X - from.X;
        var deltaY = to.Y - from.Y;
        var signX = Math.Sign(deltaX);
        var signY = Math.Sign(deltaY);
        if (Math.Abs(deltaX) * StraightRatioDenominator > Math.Abs(deltaY) * StraightRatioNumerator)
            signY = 0;
        else if (Math.Abs(deltaY) * StraightRatioDenominator > Math.Abs(deltaX) * StraightRatioNumerator)
            signX = 0;

        return Direction8Extensions.CreateFromDelta(new IntVector2(signX, signY)) ?? Direction8.Down;
    }
}
