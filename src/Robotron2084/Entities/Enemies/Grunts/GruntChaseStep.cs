using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;

namespace Robotron2084.Entities.Enemies.Grunts;

/// <summary>The step a grunt takes towards the player.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRP8.ASM</c> <c>ROB1B</c> to <c>ROB4A</c></item>
///         <item>Disassembly: <c>MOVE_GRUNT</c> (<c>$39E6</c>) from <c>$39EF</c> to <c>$3A29</c></item>
///     </list>
///     Sideways and up-and-down are worked out separately. Sideways, the robot always steps: towards the player, or
///     to the right when it is in the same column as the player. Up and down, it steps towards the player, with two
///     odd cases: a robot exactly one row above or below the player does not step, and a robot level with the player
///     steps down. A step that would leave the playfield is not taken.
/// </remarks>
internal static class GruntChaseStep
{
    /// <summary>How far one step moves a robot sideways, in port pixels.</summary>
    internal static readonly int StepXPixels = ScreenSize.ToPortPixelsFromColumns(StepColumns);

    /// <summary>How many rows above or below the player a robot is when it makes no step up or down.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRP8.ASM</c> <c>ROB2</c> and the <c>CMPB #$FE</c> before <c>ROB2A</c>: a
    ///             robot only 1 row above or below the player does not move up or down.
    ///         </item>
    ///         <item>Disassembly: <c>MOVE_GRUNT</c> (<c>$39E6</c>) at <c>$39F5</c> and <c>$39FD</c>.</item>
    ///     </list>
    /// </remarks>
    private const int StayPutGapRows = 1;

    /// <summary>How far a step goes sideways towards the player, in columns.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRP8.ASM</c> <c>ROB3</c> to <c>ROB4A</c>, a step of 2 columns.</item>
    ///         <item>Disassembly: <c>MOVE_GRUNT</c> (<c>$39E6</c>) at <c>$3A15</c> and <c>$3A1D</c>.</item>
    ///     </list>
    /// </remarks>
    private const int StepColumns = 2;

    /// <summary>How far a step goes up or down towards the player, in rows.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRP8.ASM</c> <c>ROB1B</c> to <c>ROB2A</c>, a step of 4 rows.</item>
    ///         <item>Disassembly: <c>MOVE_GRUNT</c> (<c>$39E6</c>) at <c>$39F9</c> and <c>$3A01</c>.</item>
    ///     </list>
    /// </remarks>
    private const int StepRows = 4;

    /// <summary>A grunt always leaves this many columns empty next to the right wall. It can touch the other three walls.</summary>
    /// <remarks>
    ///     Disassembly: <c>$3A21</c>, <c>CMPB #$8A</c> for a grunt 5 columns wide, where the wall is drawn at <c>$90</c>. Down, the
    ///     limit is <c>$DE</c> (<c>$3A05</c>) for one 13 rows tall, where the wall is drawn at <c>$EB</c>.
    /// </remarks>
    private const int ColumnsFromRightWallMin = 0x90 - 0x8A - 5;

    private static readonly int ColumnPixels = ScreenSize.ToPortPixelsFromColumns(1);

    /// <summary>One row, in port pixels.</summary>
    private static readonly int RowPixels = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>How far one step moves a robot up or down, in port pixels.</summary>
    private static readonly int StepYPixels = ScreenSize.ToPortPixelsFromArcadePixels(StepRows);

    /// <summary>Works out where a robot is after one step towards the player.</summary>
    /// <param name="position">The robot's top-left corner now, in port pixels.</param>
    /// <param name="playerPosition">The player's top-left corner.</param>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <param name="size">The robot's size, in port pixels.</param>
    /// <returns>Where the robot's top-left corner is after the step.</returns>
    public static IntVector2 GetNextPosition(IntVector2 position, IntVector2 playerPosition, Rectangle playfieldBounds, (int Width, int Height) size)
    {
        var columnsRightOfPlayer = GetQuotientRoundedDown(position.X - playerPosition.X, ColumnPixels);
        var rowsBelowPlayer = GetQuotientRoundedDown(position.Y - playerPosition.Y, RowPixels);

        var dx = StepXPixels;
        if (columnsRightOfPlayer > 0)
            dx = -StepXPixels;

        var dy = GetStepY(rowsBelowPlayer);
        var y = position.Y + dy;
        if (dy != 0 && y >= playfieldBounds.Y && y + size.Height <= playfieldBounds.Bottom)
            position = position with { Y = y };

        var x = position.X + dx;
        var lastX = playfieldBounds.Right - size.Width - (ColumnsFromRightWallMin * ColumnPixels);
        if (x >= playfieldBounds.X && x <= lastX)
            position = position with { X = x };

        return position;
    }

    /// <summary>Gets how far the step goes up or down.</summary>
    /// <param name="rowsBelowPlayer">How many rows the robot is below the player, or a negative number when it is above.</param>
    /// <returns>The distance in port pixels, which is negative for up and 0 when the robot stays on its row.</returns>
    private static int GetStepY(int rowsBelowPlayer)
    {
        if (rowsBelowPlayer > 0)
            return rowsBelowPlayer > StayPutGapRows ? -StepYPixels : 0;

        return rowsBelowPlayer != -StayPutGapRows ? StepYPixels : 0;
    }

    /// <summary>Divides, rounding towards the lower number, so a gap in pixels becomes a whole number of columns or rows.</summary>
    /// <param name="pixels">The gap in port pixels, which may be negative.</param>
    /// <param name="unitPixels">How many port pixels make one column or one row.</param>
    private static int GetQuotientRoundedDown(int pixels, int unitPixels)
    {
        return (int)Math.Floor(pixels / (double)unitPixels);
    }
}
