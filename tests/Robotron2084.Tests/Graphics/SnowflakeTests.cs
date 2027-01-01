using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>The flakes of the snow on the title page. Port only: the arcade has no snow.</summary>
public sealed class SnowflakeTests
{
    /// <summary>The bottom of the screen, in 256ths of an arcade pixel.</summary>
    private const int ScreenBottom = ScreenSize.HeightInArcadePixels * ScreenSize.SubpixelsPerPixel;

    /// <summary>The right of the screen, in 256ths of an arcade pixel.</summary>
    private const int ScreenRight = ScreenSize.WidthInArcadePixels * ScreenSize.SubpixelsPerPixel;

    /// <summary>The grunt's height, in arcade pixels.</summary>
    private const int GruntHeightArcadePixels = 13;

    /// <summary>How many ticks a flake is followed for: two minutes at 60 ticks a second.</summary>
    private const int TicksToRun = 7200;

    [Fact]
    public void AFlakeInFront_StartsOutOfSightAboveTheScreen_AndOneBehindStartsOnIt()
    {
        foreach (var snowflake in CreateOneOfEachSize())
            if (snowflake.IsBehindLogos)
                Assert.InRange(snowflake.Y, 0, ScreenBottom);
            else
                Assert.True(snowflake.Y <= -GetSize(snowflake));
    }

    [Fact]
    public void MostFlakes_AreTinyOnesInTheBackground()
    {
        var tinyFlakeCount = Snowstorm.SizeRows
            .Where(row => row is { SizeArcadePixels: 1 or 2, IsBehindLogos: true })
            .Sum(row => row.FlakeCount);

        Assert.True(tinyFlakeCount * 2 > Snowstorm.SizeRows.Sum(row => row.FlakeCount));
    }

    [Fact]
    public void EveryFlake_OnlyEverFalls_AndGoesRightOffTheBottomBeforeItStartsAgainAtTheTop()
    {
        foreach (var snowflake in CreateOneOfEachSize())
            Assert.True(CountRestarts(snowflake) > 1);
    }

    [Fact]
    public void EveryFlake_StaysWithinItsOwnSizeOfTheScreensSides()
    {
        foreach (var snowflake in CreateOneOfEachSize())
            for (var tick = 0; tick < TicksToRun; tick++)
            {
                snowflake.Update();
                Assert.InRange(snowflake.X, -GetSize(snowflake), ScreenRight + GetSize(snowflake));
            }
    }

    [Fact]
    public void AFlake_SwingsBothWays_AndTurns()
    {
        // A fall speed of 1 leaves no wind, so every sideways move is the swing.
        var snowflake = new Snowflake(new SnowflakeSizeRow(8, 1, 1, 1, Color.White, false), new Random(7));
        var moves = new List<int>();
        var turns = new HashSet<int>();
        for (var tick = 0; tick < 600; tick++)
        {
            var previousX = snowflake.X;
            snowflake.Update();
            moves.Add(snowflake.X - previousX);
            turns.Add(snowflake.Turn);
            Assert.InRange(snowflake.Turn, 0, Snowflake.FullTurn - 1);
        }

        Assert.Contains(moves, move => move > 0);
        Assert.Contains(moves, move => move < 0);
        Assert.True(turns.Count > 1);
    }

    [Fact]
    public void NoFlake_IsAsBigAsAGrunt()
    {
        Assert.All(Snowstorm.SizeRows, snowflakeSizeRow => Assert.True(snowflakeSizeRow.SizeArcadePixels < GruntHeightArcadePixels));
    }

    [Fact]
    public void SomeFlakesAreBehindTheLogos_AndTheyAreSmallerThanEveryFlakeInFront()
    {
        var biggestBehind = Snowstorm.SizeRows.Where(row => row.IsBehindLogos).Max(row => row.SizeArcadePixels);
        var smallestInFront = Snowstorm.SizeRows.Where(row => !row.IsBehindLogos).Min(row => row.SizeArcadePixels);

        Assert.True(biggestBehind < smallestInFront);
    }

    [Fact]
    public void TheFurtherAwayAFlakeIs_TheGreyerItIs_AndTheNearestAreWhite()
    {
        var shades = Snowstorm.SizeRows.OrderBy(row => row.SizeArcadePixels).Select(row => row.Shade).ToList();

        Assert.All(shades, shade => Assert.True(shade.R == shade.G && shade.G == shade.B));
        Assert.All(shades.Zip(shades.Skip(1)), pair => Assert.True(pair.First.R < pair.Second.R));
        Assert.Equal(Color.White, shades[^1]);
    }

    /// <summary>Lets a flake fall, checks that it only starts again once it is off the bottom, and counts how often it does.</summary>
    private static int CountRestarts(Snowflake snowflake)
    {
        var timesRestarted = 0;
        for (var tick = 0; tick < TicksToRun; tick++)
        {
            var previousY = snowflake.Y;
            snowflake.Update();
            if (snowflake.Y > previousY)
                continue;

            timesRestarted++;
            Assert.True(previousY > ScreenBottom);
            Assert.Equal(-GetSize(snowflake), snowflake.Y);
        }

        return timesRestarted;
    }

    /// <summary>Makes a flake of each size in the snowstorm.</summary>
    private static List<Snowflake> CreateOneOfEachSize()
    {
        var random = new Random(7);
        return [.. Snowstorm.SizeRows.Select(snowflakeSizeRow => new Snowflake(snowflakeSizeRow, random))];
    }

    /// <summary>Gets a flake's size in 256ths of an arcade pixel.</summary>
    private static int GetSize(Snowflake snowflake)
    {
        return snowflake.SizeArcadePixels * ScreenSize.SubpixelsPerPixel;
    }
}
