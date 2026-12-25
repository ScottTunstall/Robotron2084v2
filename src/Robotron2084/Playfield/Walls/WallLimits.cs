using Microsoft.Xna.Framework;
using Robotron2084.Core;

namespace Robotron2084.Playfield.Walls;

/// <summary>Says how near to the wall things may go. The arcade has two limits, and each kind of thing uses one of them.</summary>
/// <remarks>
///     Both are measured in whole columns and rows, so the part of a column left over sideways is ignored, as it is in the
///     arcade. The arcade's wall is drawn at columns <c>$06</c> and <c>$90</c> and at rows <c>$17</c> and <c>$EB</c>
///     (<c>DRAW_BORDER_WALLS</c>, <c>$3526</c>).
/// </remarks>
public static class WallLimits
{
    /// <summary>How many columns or rows are left empty next to the right wall and the bottom wall by <see cref="IsClearOfWall" />.</summary>
    private const int GapFromRightAndBottomWalls = 1;

    /// <summary>
    ///     Says whether a box is inside the wall with a column to spare on the right and a row to spare at the bottom. Hulks,
    ///     brains, progs, tanks and family members keep to this.
    /// </summary>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <param name="box">The box to test, in port pixels.</param>
    /// <remarks>Disassembly: <c>$009E</c>, which refuses anything past column <c>$8F</c> or row <c>$EA</c>.</remarks>
    public static bool IsClearOfWall(Rectangle playfieldBounds, Rectangle box)
    {
        return FitsColumns(playfieldBounds, box.X, box.Width, GapFromRightAndBottomWalls)
               && FitsRows(playfieldBounds, box.Y, box.Height, GapFromRightAndBottomWalls);
    }

    /// <summary>Says whether a box is inside the wall, right up to it on every side. The player keeps to this.</summary>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <param name="box">The box to test, in port pixels.</param>
    /// <remarks>
    ///     Disassembly: <c>$2FE3</c> to <c>$2FF8</c>. The player can go half a column further right than the last whole column.
    /// </remarks>
    public static bool IsInsideWall(Rectangle playfieldBounds, Rectangle box)
    {
        return FitsColumns(playfieldBounds, box.X, box.Width, 0) && FitsRows(playfieldBounds, box.Y, box.Height, 0);
    }

    private static bool FitsColumns(Rectangle playfieldBounds, int x, int width, int gapColumns)
    {
        var column = ScreenSize.ToWholeColumns(x - playfieldBounds.X);
        var lastColumn = ScreenSize.ToWholeColumns(playfieldBounds.Width - width) - gapColumns;
        return column >= 0 && column <= lastColumn;
    }

    private static bool FitsRows(Rectangle playfieldBounds, int y, int height, int gapRows)
    {
        var row = ScreenSize.ToWholeRows(y - playfieldBounds.Y);
        var lastRow = ScreenSize.ToWholeRows(playfieldBounds.Height - height) - gapRows;
        return row >= 0 && row <= lastRow;
    }
}
