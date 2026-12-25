using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>
///     Pins the arcade's mover for things that drift (<c>$DCFF</c>, <c>$DD90</c>). It moves sideways and up and down apart, and
///     leaves out a half that would go into the wall.
/// </summary>
public sealed class ObjectMoverTests
{
    private static readonly Rectangle Bounds = new(40, 30, 400, 300);

    [Fact]
    public void TheFractionOfAPixelIsKeptForTheNextMove()
    {
        IntVector2 halfAPixel = new(ScreenSize.SubpixelsPerPixel / 2, 0);

        var (first, remainder) = Move(new IntVector2(100, 100), IntVector2.Zero, halfAPixel);
        var (second, _) = Move(first, remainder, halfAPixel);

        Assert.Equal(new IntVector2(100, 100), first);
        Assert.Equal(new IntVector2(101, 100), second);
    }

    /// <summary>ROM <c>$DD15</c> and <c>$DD28</c>: each half has its own check, so a spheroid slides along a wall.</summary>
    [Fact]
    public void AMoveIntoTheRightWall_StillGoesDown()
    {
        IntVector2 againstTheRightWall = new(Bounds.Right - 20, 100);

        var (position, remainder) = Move(againstTheRightWall, new IntVector2(7, 0), GetVelocity(4, 2));

        Assert.Equal(againstTheRightWall + new IntVector2(0, 2), position);
        Assert.Equal(7, remainder.X);
    }

    [Fact]
    public void AMoveIntoTheBottomWall_StillGoesSideways()
    {
        IntVector2 againstTheBottomWall = new(100, Bounds.Bottom - 30);

        var (position, _) = Move(againstTheBottomWall, IntVector2.Zero, GetVelocity(4, 2));

        Assert.Equal(againstTheBottomWall + new IntVector2(4, 0), position);
    }

    private static IntVector2 GetVelocity(int x, int y)
    {
        return new IntVector2(x, y) * ScreenSize.SubpixelsPerPixel;
    }

    private static (IntVector2 Position, IntVector2 RemainderSubpixels) Move(IntVector2 position, IntVector2 remainderSubpixels, IntVector2 velocitySubpixels)
    {
        return ObjectMover.Move(position, remainderSubpixels, velocitySubpixels, (20, 30), Bounds);
    }
}
