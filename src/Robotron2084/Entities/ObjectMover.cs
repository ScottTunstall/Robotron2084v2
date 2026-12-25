using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;

namespace Robotron2084.Entities;

/// <summary>
///     Moves anything that drifts at a speed of its own: spheroids, enforcers, quarks, sparks and tank shells. The arcade
///     moves them all with one routine, once each arcade frame.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRS22.ASM</c> <c>OPB80</c>.</item>
///         <item>
///             Disassembly: <c>MOVE_ALL_SPHEROIDS_ENFORCERS_SPARKS_AND_DRAW_IF_BELOW_RASTER_BEAM</c> (<c>$DD90</c>) and the
///             copy of it at <c>$DCFF</c>. The sideways part of a move and the up-or-down part are tested apart. A part that
///             would go into the wall is not made, and changes nothing, not even the fraction of a pixel left over. The
///             arcade tests whole columns and rows (<c>$DD15</c>, <c>$DD28</c>). The port draws the pixels in between, so it
///             tests pixels, and nothing is drawn over the wall.
///         </item>
///     </list>
/// </remarks>
internal static class ObjectMover
{
    /// <summary>Works out one move.</summary>
    /// <param name="position">The top-left corner before the move, in port pixels.</param>
    /// <param name="remainderSubpixels">The fraction of a pixel left over from the last move, in 256ths of a pixel.</param>
    /// <param name="velocitySubpixels">How far it goes on each move, in 256ths of a pixel.</param>
    /// <param name="size">How big it is, in port pixels.</param>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <returns>The top-left corner after the move, and the fraction of a pixel left over from it.</returns>
    public static (IntVector2 Position, IntVector2 RemainderSubpixels) Move(IntVector2 position, IntVector2 remainderSubpixels,
        IntVector2 velocitySubpixels, (int Width, int Height) size, Rectangle playfieldBounds)
    {
        var x = MoveOneWay(position.X, remainderSubpixels.X, velocitySubpixels.X);
        if (x.Position >= playfieldBounds.X && x.Position + size.Width <= playfieldBounds.Right)
        {
            position = position with { X = x.Position };
            remainderSubpixels = remainderSubpixels with { X = x.RemainderSubpixels };
        }

        var y = MoveOneWay(position.Y, remainderSubpixels.Y, velocitySubpixels.Y);
        if (y.Position >= playfieldBounds.Y && y.Position + size.Height <= playfieldBounds.Bottom)
        {
            position = position with { Y = y.Position };
            remainderSubpixels = remainderSubpixels with { Y = y.RemainderSubpixels };
        }

        return (position, remainderSubpixels);
    }

    private static (int Position, int RemainderSubpixels) MoveOneWay(int position, int remainderSubpixels, int velocitySubpixels)
    {
        var subpixels = remainderSubpixels + velocitySubpixels;
        var step = subpixels >> ScreenSize.SubpixelBits;
        return (position + step, subpixels - (step << ScreenSize.SubpixelBits));
    }
}
