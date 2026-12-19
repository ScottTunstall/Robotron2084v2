using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.LastLifeLost;
using Xunit;

namespace Robotron2084.Tests.Playfield.LastLifeLost;

/// <summary>
///     Which way a robot or a family member looks to see the dead player: the nearest of the eight ways to the line from
///     it to the body.
/// </summary>
public sealed class LookWayTests
{
    private static readonly Point Body = new(300, 200);

    [Theory]
    [InlineData(200, 200, Direction8.Right)]
    [InlineData(400, 200, Direction8.Left)]
    [InlineData(300, 100, Direction8.Down)]
    [InlineData(300, 300, Direction8.Up)]
    public void ALookerInLineWithTheBodyLooksStraightAtIt(int x, int y, Direction8 expected)
    {
        Assert.Equal(expected, LookWay.Get(new Point(x, y), Body));
    }

    [Theory]
    [InlineData(200, 100, Direction8.DownRight)]
    [InlineData(400, 100, Direction8.DownLeft)]
    [InlineData(200, 300, Direction8.UpRight)]
    [InlineData(400, 300, Direction8.UpLeft)]
    public void ALookerOnASlantFromTheBodyLooksSlantingAtIt(int x, int y, Direction8 expected)
    {
        Assert.Equal(expected, LookWay.Get(new Point(x, y), Body));
    }

    [Theory]
    [InlineData(200, 160, Direction8.Right)]
    [InlineData(260, 100, Direction8.Down)]
    [InlineData(200, 170, Direction8.Right)]
    [InlineData(200, 150, Direction8.DownRight)]
    public void ALookerNearlyInLineLooksStraight_AndOneFurtherOffLooksSlanting(int x, int y, Direction8 expected)
    {
        Assert.Equal(expected, LookWay.Get(new Point(x, y), Body));
    }

    [Fact]
    public void ALookerOnTheBodyLooksOutOfTheScreen()
    {
        Assert.Equal(Direction8.Down, LookWay.Get(Body, Body));
    }
}
