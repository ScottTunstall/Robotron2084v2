using Robotron2084.Entities;
using Robotron2084.Entities.Players;
using Robotron2084.States.Menus;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>The menu page's cursor: player 1, who runs up or down to the row that is selected. Port only.</summary>
public sealed class PlayerMenuCursorTests
{
    private const int TopRow = 190;
    private const int NextRow = 216;

    /// <summary>More ticks than he needs to get from any row to any other.</summary>
    private const int TicksToArrive = 60;

    [Fact]
    public void HeStartsAtTheRow_StandingStillFacingTheFront()
    {
        var cursor = new PlayerMenuCursor(TopRow);

        cursor.Update(TopRow);

        Assert.Equal(TopRow, cursor.Y);
        Assert.Equal(GetFirstFrame(WalkSequence.Down), cursor.GetAnimationFrameIndex());
    }

    [Theory]
    [InlineData(TopRow, NextRow, WalkSequence.Down)]
    [InlineData(NextRow, TopRow, WalkSequence.Up)]
    public void HeRunsTheWayTheSelectionWent_AndStopsAtItsRow(int fromRow, int toRow, WalkSequence walkSequence)
    {
        var cursor = new PlayerMenuCursor(fromRow);
        List<int> places = [];
        HashSet<int> framesOnTheWay = [];
        for (var tick = 0; tick < TicksToArrive && cursor.Y != toRow; tick++)
        {
            cursor.Update(toRow);
            places.Add(cursor.Y);
            framesOnTheWay.Add(cursor.GetAnimationFrameIndex());
        }

        Assert.True(places.Count > 1, "he must run there, not jump");
        Assert.Equal(places.Order(), toRow > fromRow ? places : Enumerable.Reverse(places));
        Assert.All(places, place => Assert.InRange(place, TopRow, NextRow));
        Assert.True(framesOnTheWay.Count > 1, "his legs must move");
        Assert.All(framesOnTheWay, frame => Assert.Contains(frame, GetFrames(walkSequence)));

        cursor.Update(toRow);

        Assert.Equal(toRow, cursor.Y);
        Assert.Equal(GetFirstFrame(WalkSequence.Down), cursor.GetAnimationFrameIndex());
    }

    [Fact]
    public void WhenTheSelectionGoesBackBeforeHeArrives_HeTurnsRound()
    {
        var cursor = new PlayerMenuCursor(TopRow);
        cursor.Update(NextRow);
        cursor.Update(NextRow);
        var turningPlace = cursor.Y;

        cursor.Update(TopRow);

        Assert.True(cursor.Y < turningPlace);
        Assert.Equal(GetFirstFrame(WalkSequence.Up), cursor.GetAnimationFrameIndex());
    }

    private static int GetFirstFrame(WalkSequence walkSequence)
    {
        return Player.GetWalkAnimationFrameIndex(walkSequence, 0);
    }

    private static IEnumerable<int> GetFrames(WalkSequence walkSequence)
    {
        return Enumerable.Range(0, Player.WalkCycleLength).Select(step => Player.GetWalkAnimationFrameIndex(walkSequence, step));
    }
}
