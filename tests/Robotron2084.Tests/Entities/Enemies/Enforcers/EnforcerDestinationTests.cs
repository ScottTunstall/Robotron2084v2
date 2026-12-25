using Robotron2084.Entities.Enemies.Enforcers;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Enforcers;

/// <summary>
///     Pins the spot an enforcer heads for, against <c>PICK_ENFORCER_DESTINATION</c> (<c>$13B5</c>). Columns and rows are
///     counted from the inside of the left and top walls, which are column <c>$07</c> and row <c>$18</c>.
/// </summary>
public sealed class EnforcerDestinationTests
{
    /// <summary>
    ///     ROM <c>$13C2</c>: a column below <c>$07</c> becomes <c>$07</c>. One that goes below 0 wraps round to a large number,
    ///     and the check for the right wall (<c>$13C8</c>) looks at a register that is always 0, so it never helps.
    /// </summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(-7, 0)]
    [InlineData(-8, 0xFF - 0x07)]
    [InlineData(-16, 0xF7 - 0x07)]
    [InlineData(150, 150)]
    public void TheColumnIsOnlyHeldAtTheLeftWall(int column, int expected)
    {
        Assert.Equal(expected, Enforcer.GetDestinationColumn(column));
    }

    /// <summary>ROM <c>$13E6</c> to <c>$13F8</c>: held at rows <c>$18</c> and <c>$EA</c>, but a row above <c>$0C</c> goes to the bottom.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(210, 210)]
    [InlineData(211, 210)]
    [InlineData(-1, 0)]
    [InlineData(0x0C - 0x18, 0)]
    [InlineData(0x0B - 0x18, 210)]
    public void TheRowIsHeldAtTheTopAndTheBottom_AndFarAboveTheTopGoesToTheBottom(int row, int expected)
    {
        Assert.Equal(expected, Enforcer.GetDestinationRow(row, 0xEA - 0x18));
    }
}
