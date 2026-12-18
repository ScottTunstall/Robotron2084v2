using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Hud;
using Robotron2084.States.Attract;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>
///     The fireworks behind the EXTENDED high score page: integer directions, integer motion, and bursts of every size.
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
        Assert.All(fireworks.GetShellRows(), row => Assert.True(row <= fireworksParams.LaunchRow));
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
        {
            var (left, top, right, bottom) = HighScoreTableLayout.GetFrameStroke(stroke);
            for (var column = left; column <= right; column++)
                foreach (var row in new[] { top, top + 1, bottom - 1, bottom })
                    yield return (column, row);

            for (var row = top; row <= bottom; row++)
                foreach (var column in new[] { left, left + 1, right - 2, right - 1 })
                    yield return (column, row);
        }
    }

    private static Fireworks RunDisplay()
    {
        var fireworks = new Fireworks(new Random(7), FireworksParams.WholeScreen);
        for (var tick = 0; tick < TicksToRun; tick++)
            fireworks.Update();

        return fireworks;
    }
}
