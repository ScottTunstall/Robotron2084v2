using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Palette;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>
///     The doors in the playfield's walls (port only; notes §151, §157): two panels that slide apart from the middle, that
///     open in the wall the playfield says, announce that they are open, and shut when the playfield says, as often as it says.
/// </summary>
public sealed class WallDoorTests
{
    private const int TicksLimit = 20_000;

    private static readonly Rectangle Playfield = new(40, 40, 600, 320);

    [Fact]
    public void ADoorStartsShut_AndStaysShutUntilToldToOpen()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var door = CreateDoor(WallDoorSide.North, doorEvents);

        for (var tick = 0; tick < TicksLimit; tick++)
            door.Tick();

        Assert.True(door.IsShut());
        Assert.Equal(0, door.GetOpenLength());
        Assert.Empty(doorEvents.OpenedDoors);
    }

    [Fact]
    public void ADoorToldToOpen_SlidesOpen_AnnouncesItOnceWhenWideOpen_AndStaysOpenUntilToldToShut()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var door = CreateDoor(WallDoorSide.North, doorEvents);

        door.Open();
        var lengths = new List<int>();
        for (var tick = 0; tick < WallDoorTuning.OpenTicks; tick++)
        {
            Assert.Empty(doorEvents.OpenedDoors);
            door.Tick();
            lengths.Add(door.GetOpenLength());
        }

        Assert.Equal([door], doorEvents.OpenedDoors);
        Assert.True(door.IsWideOpen());
        Assert.Equal(lengths.Order(), lengths); // it only ever opens further while it is opening
        Assert.Equal(door.GapLength, lengths[^1]);

        for (var tick = 0; tick < TicksLimit; tick++)
            door.Tick();

        Assert.True(door.IsWideOpen());
        Assert.Single(doorEvents.OpenedDoors);
    }

    [Fact]
    public void ADoorToldToShut_SlidesShut()
    {
        var door = CreateWideOpenDoor(WallDoorSide.East, new RecordingWallDoorEvents());

        door.Close();
        var lengths = new List<int>();
        for (var tick = 0; tick < WallDoorTuning.CloseTicks; tick++)
        {
            Assert.False(door.IsShut());
            door.Tick();
            lengths.Add(door.GetOpenLength());
        }

        Assert.True(door.IsShut());
        Assert.Equal(lengths.OrderDescending(), lengths);
        Assert.Equal(0, lengths[^1]);
    }

    [Fact]
    public void AShutDoor_OpensAgainWhenTold_AndAnnouncesItAgain()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var door = CreateWideOpenDoor(WallDoorSide.West, doorEvents);
        door.Close();
        for (var tick = 0; tick < WallDoorTuning.CloseTicks; tick++)
            door.Tick();

        door.Open();
        for (var tick = 0; tick < WallDoorTuning.OpenTicks; tick++)
            door.Tick();

        Assert.True(door.IsWideOpen());
        Assert.Equal([door, door], doorEvents.OpenedDoors);
    }

    [Fact]
    public void ADoorToldToShutWhileOpening_TurnsBackFromWhereItIs()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var door = CreateDoor(WallDoorSide.South, doorEvents);
        door.Open();
        for (var tick = 0; tick < WallDoorTuning.OpenTicks / 2; tick++)
            door.Tick();
        var halfOpen = door.GetOpenLength();

        door.Close();
        door.Tick();

        Assert.InRange(door.GetOpenLength(), 1, halfOpen - 1);
        for (var tick = 0; tick < WallDoorTuning.CloseTicks; tick++)
            door.Tick();

        Assert.True(door.IsShut());
        Assert.Empty(doorEvents.OpenedDoors);
    }

    [Theory]
    [InlineData(WallDoorSide.North)]
    [InlineData(WallDoorSide.South)]
    [InlineData(WallDoorSide.East)]
    [InlineData(WallDoorSide.West)]
    public void AShutDoor_LeavesTheWallWholeBecauseItsPanelsFillTheGap(WallDoorSide side)
    {
        var wall = CreateWall();
        var withoutDoors = GetArea(wall.GetWallPieces([]));
        WallDoor[] doors = [CreateDoor(side, new RecordingWallDoorEvents())];

        var wallArea = GetArea(wall.GetWallPieces(doors));
        var panelArea = GetArea(wall.GetDoorPanels(doors));

        Assert.Equal(withoutDoors, wallArea + panelArea);
    }

    [Fact]
    public void AWideOpenDoor_HasNoPanels_AndLeavesAGapInTheWall()
    {
        var wall = CreateWall();
        var door = CreateWideOpenDoor(WallDoorSide.South, new RecordingWallDoorEvents());
        WallDoor[] doors = [door];

        Assert.Empty(wall.GetDoorPanels(doors));
        Assert.Equal(GetArea(wall.GetWallPieces([])) - door.GapLength * PlayfieldWall.Thickness,
            GetArea(wall.GetWallPieces(doors)));
    }

    [Fact]
    public void ThePanelsSlideApartFromTheMiddleOfTheOpening()
    {
        var wall = CreateWall();
        var door = CreateDoor(WallDoorSide.North, new RecordingWallDoorEvents());
        door.Open();
        for (var tick = 0; tick < WallDoorTuning.OpenTicks / 2; tick++)
            door.Tick();

        var panels = wall.GetDoorPanels([door]);

        var left = panels.OrderBy(panel => panel.X).First();
        var right = panels.OrderBy(panel => panel.X).Last();
        Assert.Equal(door.GetStart(), left.X); // each panel stays at its own end of the opening
        Assert.Equal(door.GetEnd(), right.Right);
        Assert.True(left.Right < door.Centre && right.X > door.Centre); // the middle of the opening is clear
    }

    [Theory]
    [InlineData(WallDoorSide.North)]
    [InlineData(WallDoorSide.South)]
    [InlineData(WallDoorSide.East)]
    [InlineData(WallDoorSide.West)]
    public void Open_PutsADoorInTheWallItIsTold_OutOfTheCorners(WallDoorSide side)
    {
        var margin = ScreenSize.ToPortPixelsFromArcadePixels(WallDoorTuning.CornerMarginArcadePixels);
        var wallStart = Playfield.Y;
        var wallEnd = Playfield.Bottom;
        if (side is WallDoorSide.North or WallDoorSide.South)
        {
            wallStart = Playfield.X;
            wallEnd = Playfield.Right;
        }

        for (var seed = 1; seed <= 20; seed++)
        {
            var wallDoors = new WallDoors(Playfield, new Random(seed), new RecordingWallDoorEvents());

            wallDoors.Open(side);

            wallDoors.Update();
            var door = Assert.Single(wallDoors.Doors);
            Assert.Equal(side, door.Side);
            Assert.InRange(door.GetStart(), wallStart + margin, wallEnd - margin);
            Assert.InRange(door.GetEnd(), wallStart + margin, wallEnd - margin);
        }
    }

    [Fact]
    public void TheDoorsAnnounceTheyAreOpen_AndShutOnlyTheWallTheyAreTold_WhichLeavesTheListOnceShut()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var wallDoors = new WallDoors(Playfield, new Random(1), doorEvents);
        wallDoors.Open(WallDoorSide.North);
        wallDoors.Open(WallDoorSide.South);
        for (var tick = 0; tick < WallDoorTuning.OpenTicks; tick++)
            wallDoors.Update();

        Assert.Equal([WallDoorSide.North, WallDoorSide.South], doorEvents.OpenedDoors.Select(door => door.Side));

        wallDoors.Close(WallDoorSide.North);
        for (var tick = 0; tick < WallDoorTuning.CloseTicks; tick++)
            wallDoors.Update();

        Assert.Equal(WallDoorSide.South, Assert.Single(wallDoors.Doors).Side);
    }

    [Fact]
    public void AWallCanBeOpenedAndShutAsOftenAsItIsTold_ItsDoorStayingWhereItWas()
    {
        var doorEvents = new RecordingWallDoorEvents();
        var wallDoors = new WallDoors(Playfield, new Random(1), doorEvents);
        for (var time = 0; time < 3; time++)
        {
            wallDoors.Open(WallDoorSide.East);
            for (var tick = 0; tick < WallDoorTuning.OpenTicks; tick++)
                wallDoors.Update();
            wallDoors.Close(WallDoorSide.East);
            for (var tick = 0; tick < WallDoorTuning.CloseTicks; tick++)
                wallDoors.Update();

            Assert.Empty(wallDoors.Doors);
        }

        Assert.Equal(3, doorEvents.OpenedDoors.Count);
        Assert.Single(doorEvents.OpenedDoors.Distinct());
    }

    [Fact]
    public void AWallToldToOpen_IsAmongTheDoorsAtOnce_BeforeItHasMoved()
    {
        var wallDoors = new WallDoors(Playfield, new Random(1), new RecordingWallDoorEvents());

        wallDoors.Open(WallDoorSide.North);

        Assert.Equal(0, Assert.Single(wallDoors.Doors).GetOpenLength());
    }

    [Fact]
    public void ShuttingAWallThatHasNeverOpened_DoesNothing()
    {
        var wallDoors = new WallDoors(Playfield, new ScriptedRandom(), new RecordingWallDoorEvents());

        wallDoors.Close(WallDoorSide.North);
        wallDoors.Update();

        Assert.Empty(wallDoors.Doors);
    }

    private static WallDoor CreateDoor(WallDoorSide side, IWallDoorEvents doorEvents)
    {
        return new WallDoor(side, 300, 80, doorEvents);
    }

    private static WallDoor CreateWideOpenDoor(WallDoorSide side, IWallDoorEvents doorEvents)
    {
        var door = CreateDoor(side, doorEvents);
        door.Open();
        for (var tick = 0; tick < WallDoorTuning.OpenTicks; tick++)
            door.Tick();

        return door;
    }

    private static PlayfieldWall CreateWall()
    {
        return new PlayfieldWall(Playfield, new WallColourCycle());
    }

    private static int GetArea(IEnumerable<Rectangle> rectangles)
    {
        return rectangles.Sum(rectangle => rectangle.Width * rectangle.Height);
    }
}
