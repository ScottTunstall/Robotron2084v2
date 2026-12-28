using Microsoft.Xna.Framework;
using Robotron2084.Core;

namespace Robotron2084.Playfield.Walls.Models;

/// <summary>A short flash of colour where a laser has run into the wall. It shrinks to its middle just before it goes.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>LASDIE</c>, which draws it in
///             <c>LASCOL</c> and waits with <c>NAP 2</c>, then leaves its middle for <c>NAP 1</c>
///         </item>
///         <item>Disassembly: <c>LASER_HIT_WALL</c> ($3389)</item>
///     </list>
/// </remarks>
/// <param name="FullBounds">Where the flash is drawn at first.</param>
/// <param name="MiddleBounds">The middle of the flash, which is all that is drawn at the end.</param>
/// <param name="RemainingClockUnits">How long the flash has left, in clock units (notes §52).</param>
internal sealed record LaserWallFlare(
    Rectangle FullBounds,
    Rectangle MiddleBounds,
    int RemainingClockUnits = LaserWallFlare.LifeClockUnits)
{
    /// <summary>
    ///     How long a new flash lasts, in clock units: three fiftieths of a second. It is the starting value of
    ///     <see cref="RemainingClockUnits" />, which then counts down to nothing.
    /// </summary>
    private const int LifeClockUnits = 3 * ArcadeClock.UnitsPerArcadeFrame;

    /// <summary>How much of the end of that time only the middle shows for, in clock units: a fiftieth of a second.</summary>
    private const int MiddleOnlyClockUnits = ArcadeClock.UnitsPerArcadeFrame;

    /// <summary>Gets the part of the flash that is showing now.</summary>
    public Rectangle GetVisibleBounds()
    {
        if (RemainingClockUnits <= MiddleOnlyClockUnits)
            return MiddleBounds;

        return FullBounds;
    }
}
