using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.States.Attract;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>
///     The fireworks behind the EXTENDED high score page: integer directions, integer motion, shells that arc by varying
///     amounts, and bursts of every size.
/// </summary>
public sealed class FireworksTests
{
    /// <summary>The most sparks the sky can hold: the display's limit, plus one of the largest bursts that went up before it.</summary>
    private const int MostSparksAtOnce = 360 + (72 * 3);

    /// <summary>How many ticks the display is run for: two minutes at 60 ticks a second.</summary>
    private const int TicksToRun = 7200;

    [Fact]
    public void TheDirections_AreSixtyFourWholeNumberStepsOfLength256_EvenlyRoundTheCircle()
    {
        var directions = FireworkDirections.All;

        Assert.Equal(64, directions.Count);
        foreach (var direction in directions)
        {
            var squaredLength = (direction.X * direction.X) + (direction.Y * direction.Y);
            Assert.InRange(squaredLength, (FireworkDirections.One - 1) * (FireworkDirections.One - 1),
                (FireworkDirections.One + 1) * (FireworkDirections.One + 1));
        }

        // Each direction has its opposite half a turn later, so a burst is even all round.
        for (var index = 0; index < directions.Count / 2; index++)
        {
            Assert.Equal(-directions[index].X, directions[index + (directions.Count / 2)].X);
            Assert.Equal(-directions[index].Y, directions[index + (directions.Count / 2)].Y);
        }
    }

    [Fact]
    public void ASpark_MovesByItsSpeed_SlowsByAShift_AndFallsByGravity()
    {
        var spark = new FireworkSpark(1000, 2000, 320, -64, 10, 0, 0);

        spark.Update(3, 5);

        Assert.Equal((1320, 1936), (spark.X, spark.Y));
        Assert.Equal(320 - (320 >> 5), spark.VelocityX);
        Assert.Equal(-64 - (-64 >> 5) + 3, spark.VelocityY);
        Assert.Equal(9, spark.TicksLeft);
    }

    [Fact]
    public void ASparksColour_MovesOnEveryFewTicks_RoundAndRound()
    {
        var spark = new FireworkSpark(0, 0, 0, 0, 100, 0, 0);
        var coloursSeen = new List<int>();

        for (var tick = 0; tick < 100; tick++)
        {
            coloursSeen.Add(Fireworks.GetColourIndex(spark));
            spark.Update(0, 5);
        }

        Assert.Equal(0, coloursSeen[0]);
        Assert.True(coloursSeen.Distinct().Count() > 1);
        Assert.Contains(coloursSeen.Zip(coloursSeen.Skip(1)), pair => pair.Second < pair.First);
    }

    [Fact]
    public void ABurst_IsManyColoured()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);
        while (fireworks.GetSparkCount() == 0)
            fireworks.Update();

        Assert.True(fireworks.GetSparkColourIndices().Distinct().Count() > 1);
    }

    [Fact]
    public void OnTheExtendedPage_ShellsStartOnePixelAboveTheFrame()
    {
        var fireworksParams = HighScorePages.CreateExtendedFireworksParams();
        var fireworks = new Fireworks(new Random(7), fireworksParams);
        var bottomEdgeTopRow = HighScoreTableLayout.GetFrameStroke(HighScoreTableLayout.FrameEraseLastStroke + 1).Bottom - 1;

        while (fireworks.GetShellCount() == 0)
            fireworks.Update();

        Assert.Equal(bottomEdgeTopRow - 1, fireworksParams.LaunchRow);
        Assert.All(fireworks.GetShellPositions(), position => Assert.True(position.Y <= fireworksParams.LaunchRow));
    }

    [Fact]
    public void OnTheExtendedPage_NoShellEverFliesOverTheFrame()
    {
        var fireworks = new Fireworks(new Random(7), HighScorePages.CreateExtendedFireworksParams());

        for (var tick = 0; tick < TicksToRun; tick++)
        {
            fireworks.Update();
            foreach (var position in fireworks.GetShellPositions())
                Assert.True(fireworks.IsDrawnAt(position.X, position.Y), $"a shell flew over the frame at {position}");
        }
    }

    [Fact]
    public void AShell_FliesOnAnArc_AndBurstsAtTheTop()
    {
        var shell = new FireworkShell(1000, 50_000, 100, -36, 12, Fireworks.BurstRows[0], 0);

        shell.Update();
        Assert.Equal((1100, 49_964, -24), (shell.X, shell.Y, shell.VelocityY));
        Assert.False(shell.HasReachedBurstPoint());

        shell.Update();
        shell.Update();
        Assert.Equal((1300, 49_928, 0), (shell.X, shell.Y, shell.VelocityY));
        Assert.True(shell.HasReachedBurstPoint());
    }

    [Fact]
    public void TheShells_ArcAcrossTheScreen_ByVaryingAmounts()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);
        var speedsAcross = new List<int>();

        for (var tick = 0; tick < TicksToRun; tick++)
        {
            var shellCount = fireworks.GetShellCount();
            fireworks.Update();
            if (fireworks.GetShellCount() > shellCount)
                speedsAcross.Add(fireworks.GetShellVelocities()[^1].X);
        }

        Assert.Contains(speedsAcross, speed => Math.Abs(speed) < FireworkDirections.One / 4);
        Assert.Contains(speedsAcross, speed => speed > FireworkDirections.One);
        Assert.Contains(speedsAcross, speed => speed < -FireworkDirections.One);
        Assert.True(speedsAcross.Distinct().Count() > speedsAcross.Count / 2, "the shells' arcs hardly vary");
    }

    [Fact]
    public void ASquareRoot_IsTheWholeNumberRoot_RoundedDown()
    {
        foreach (var value in new[] { 0, 1, 2, 3, 4, 15, 16, 17, 99, 100, 245_760, 1_124_352, int.MaxValue })
        {
            var root = (long)Fireworks.GetSquareRoot(value);
            Assert.True(root * root <= value && (root + 1) * (root + 1) > value, $"the square root of {value} came out as {root}");
        }
    }

    [Fact]
    public void OnTheExtendedPage_NothingIsDrawnOnTheFramesPixels()
    {
        var fireworks = new Fireworks(new Random(7), HighScorePages.CreateExtendedFireworksParams());

        foreach (var (column, row) in GetFinishedFramePixels())
            Assert.False(fireworks.IsDrawnAt(column, row), $"the fireworks may draw on the frame at ({column}, {row})");

        var insideBottomRow = HighScoreTableLayout.GetFrameInsideBottomRow();
        Assert.True(fireworks.IsDrawnAt(HudLayout.ArcadeScreenWidth / 2, insideBottomRow));
        Assert.True(fireworks.IsDrawnAt(HudLayout.ArcadeScreenWidth / 2, HudLayout.ArcadeScreenHeight - 1));
    }

    [Fact]
    public void ABurst_IsARingAroundAFullMiddle()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);

        while (fireworks.GetSparkCount() == 0)
            fireworks.Update();

        var squaredSpeeds = fireworks.GetSparkVelocities().Select(velocity => (velocity.X * velocity.X) + (velocity.Y * velocity.Y)).ToList();
        var burstRow = Fireworks.BurstRows.Single(row => row.SparkCount == squaredSpeeds.Count);
        var squaredBurstSpeed = burstRow.SparkSpeed * burstRow.SparkSpeed;
        Assert.Equal(burstRow.CoreSparkCount, squaredSpeeds.Count(squaredSpeed => squaredSpeed * 16 < squaredBurstSpeed * 9));
        Assert.All(Fireworks.BurstRows, row => Assert.InRange(row.CoreSparkCount * 2, row.RingSparkCount - 1, row.RingSparkCount + 1));
    }

    [Fact]
    public void TheDisplay_BurstsInEverySize()
    {
        var fireworks = RunDisplay();

        Assert.All(fireworks.GetBurstCounts(), count => Assert.True(count > 0));
        Assert.Equal(Fireworks.BurstRows.Count, fireworks.GetBurstCounts().Count);
        Assert.True(Fireworks.BurstRows[0].SparkSpeed < Fireworks.BurstRows[^1].SparkSpeed);
        Assert.True(Fireworks.BurstRows[0].SparkCount < Fireworks.BurstRows[^1].SparkCount);
    }

    [Fact]
    public void TheDisplay_NeverFillsTheSky()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);
        var mostSparks = 0;

        for (var tick = 0; tick < TicksToRun; tick++)
        {
            fireworks.Update();
            mostSparks = Math.Max(mostSparks, fireworks.GetSparkCount());
        }

        Assert.InRange(mostSparks, 1, MostSparksAtOnce);
    }

    /// <summary>
    ///     Every pixel the finished frame's strokes can light, as the table page draws each stroke: the two rows of its top
    ///     and bottom, its two left columns, and the two columns just inside its right one.
    /// </summary>
    private static IEnumerable<(int Column, int Row)> GetFinishedFramePixels()
    {
        for (var stroke = HighScoreTableLayout.FrameEraseLastStroke + 1; stroke <= HighScoreTableLayout.FrameLastStroke; stroke++)
            foreach (var pixel in GetStrokePixels(stroke))
                yield return pixel;
    }

    private static IEnumerable<(int Column, int Row)> GetStrokePixels(int stroke)
    {
        var (left, top, right, bottom) = HighScoreTableLayout.GetFrameStroke(stroke);
        int[] sideColumns = [left, left + 1, right - 2, right - 1];
        int[] topAndBottomRows = [top, top + 1, bottom - 1, bottom];

        var topAndBottom = Enumerable.Range(left, right - left + 1).SelectMany(column => topAndBottomRows.Select(row => (column, row)));
        var sides = Enumerable.Range(top, bottom - top + 1).SelectMany(row => sideColumns.Select(column => (column, row)));
        return topAndBottom.Concat(sides);
    }

    private static Fireworks RunDisplay()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);
        for (var tick = 0; tick < TicksToRun; tick++)
            fireworks.Update();

        return fireworks;
    }
}
