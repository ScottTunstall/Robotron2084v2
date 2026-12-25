using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Playfield.Walls;
using Xunit;

namespace Robotron2084.Tests.Playfield.Walls;

/// <summary>
///     Pins how close things may go to the wall. The arcade draws its walls at columns <c>$06</c> and <c>$90</c> and at rows
///     <c>$17</c> and <c>$EB</c> (<c>$3526</c>), so the inside is columns <c>$07</c> to <c>$8F</c> and rows <c>$18</c> to
///     <c>$EA</c>.
/// </summary>
public sealed class WallLimitsTests
{
    private static readonly int Column = ScreenSize.ToPortPixelsFromColumns(1);
    private static readonly int Row = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>A playfield of the arcade's own size: 137 columns by 211 rows.</summary>
    private static readonly Rectangle Bounds = new(40, 30, 137 * Column, 211 * Row);

    /// <summary>
    ///     ROM <c>CHECK_OBJECT_OUT_OF_BOUNDS</c> (<c>$009E</c>): the hulk, the brain, the prog, the tank and the family. The
    ///     far edge may not reach the last column or the last row.
    /// </summary>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    [InlineData(129, 194, true)]
    [InlineData(130, 194, false)]
    [InlineData(129, 195, false)]
    public void ClearOfWall_StopsOneColumnAndOneRowShort(int column, int row, bool expected)
    {
        Assert.Equal(expected, WallLimits.IsClearOfWall(Bounds, GetBox(column, row)));
    }

    /// <summary>ROM <c>$2FE3</c> to <c>$2FF8</c>: the player goes right up to every wall.</summary>
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    [InlineData(130, 195, true)]
    [InlineData(131, 195, false)]
    [InlineData(130, 196, false)]
    public void InsideWall_GoesRightUpToIt(int column, int row, bool expected)
    {
        Assert.Equal(expected, WallLimits.IsInsideWall(Bounds, GetBox(column, row)));
    }

    [Fact]
    public void HalfAColumnIsNotSeen()
    {
        var halfwayAlong = GetBox(130, 0);
        halfwayAlong.Offset(Column / 2, 0);

        Assert.True(WallLimits.IsInsideWall(Bounds, halfwayAlong));
    }

    /// <summary>Makes a box 7 columns wide and 16 rows tall, that many columns and rows inside the top-left corner.</summary>
    private static Rectangle GetBox(int column, int row)
    {
        return new Rectangle(Bounds.X + (column * Column), Bounds.Y + (row * Row), 7 * Column, 16 * Row);
    }
}
