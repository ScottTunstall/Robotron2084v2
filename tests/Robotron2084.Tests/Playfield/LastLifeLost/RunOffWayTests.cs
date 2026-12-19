using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.LastLifeLost;
using Xunit;

namespace Robotron2084.Tests.Playfield.LastLifeLost;

/// <summary>
///     Which way a robot or a family member runs off the screen when the last life of a one-player EXTENDED game is lost:
///     the playfield is cut into thirds each way, and the runner goes out through the edges nearest the part it is in.
/// </summary>
public sealed class RunOffWayTests
{
    /// <summary>A 300 by 300 playfield, so each third is 100 pixels.</summary>
    private static readonly Rectangle PlayfieldBounds = new(100, 50, 300, 300);

    [Theory]
    [InlineData(150, 100, Direction8.UpLeft)]
    [InlineData(350, 100, Direction8.UpRight)]
    [InlineData(150, 300, Direction8.DownLeft)]
    [InlineData(350, 300, Direction8.DownRight)]
    public void ARunnerInACornerPartRunsOutThroughTheCorner(int middleX, int middleY, Direction8 expected)
    {
        Assert.Equal(expected, RunOffWay.Get(CreateRunnerBounds(middleX, middleY), PlayfieldBounds));
    }

    [Theory]
    [InlineData(250, 100, Direction8.Up)]
    [InlineData(250, 300, Direction8.Down)]
    [InlineData(150, 200, Direction8.Left)]
    [InlineData(350, 200, Direction8.Right)]
    public void ARunnerInTheMiddleOfASidePartRunsStraightOutThroughThatSide(int middleX, int middleY, Direction8 expected)
    {
        Assert.Equal(expected, RunOffWay.Get(CreateRunnerBounds(middleX, middleY), PlayfieldBounds));
    }

    [Theory]
    [InlineData(210, 200, Direction8.Left)]
    [InlineData(290, 200, Direction8.Right)]
    [InlineData(250, 160, Direction8.Up)]
    [InlineData(250, 240, Direction8.Down)]
    public void ARunnerInTheMiddlePartRunsOutThroughTheNearestSide(int middleX, int middleY, Direction8 expected)
    {
        Assert.Equal(expected, RunOffWay.Get(CreateRunnerBounds(middleX, middleY), PlayfieldBounds));
    }

    [Fact]
    public void ARunnerPartlyOutsideThePlayfieldStillRunsOutThroughTheNearestEdges()
    {
        Assert.Equal(Direction8.UpLeft, RunOffWay.Get(CreateRunnerBounds(90, 40), PlayfieldBounds));
        Assert.Equal(Direction8.DownRight, RunOffWay.Get(CreateRunnerBounds(410, 360), PlayfieldBounds));
    }

    /// <summary>Makes a 10 by 10 box around a middle point.</summary>
    private static Rectangle CreateRunnerBounds(int middleX, int middleY)
    {
        return new Rectangle(middleX - 5, middleY - 5, 10, 10);
    }
}
