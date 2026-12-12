using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Level.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Level;

/// <summary>The doors in the playfield's four walls, one to a wall: it opens a wall's door when told, and shuts it when told.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade's playfield has no doors (notes §151, §157).</item>
///         <item>
///             A wall's door is put at a random place along it, out of the corners
///             (<see cref="WallDoorTuning.CornerMarginArcadePixels" />), the first time the wall is opened, and stays there.
///         </item>
///         <item>
///             It decides nothing: the playfield says when a wall opens and when it shuts, as often as it likes. Each door
///             announces when it is open (<see cref="IWallDoorEvents" />).
///         </item>
///     </list>
/// </remarks>
public sealed class WallDoors
{
    private readonly IWallDoorEvents _doorEvents;
    private readonly Dictionary<WallDoorSide, WallDoor> _doors = new();
    private readonly Rectangle _playfieldBounds;
    private readonly Random _random;

    /// <summary>Makes the walls' doors, all shut.</summary>
    /// <param name="playfieldBounds">The play area inside the wall, in port pixels.</param>
    /// <param name="random">Where the random numbers come from. They pick where along its wall each door goes.</param>
    /// <param name="doorEvents">Where each door announces that it has opened.</param>
    public WallDoors(Rectangle playfieldBounds, Random random, IWallDoorEvents doorEvents)
    {
        _playfieldBounds = playfieldBounds;
        _random = random;
        _doorEvents = doorEvents;
    }

    /// <summary>The doors that are not shut: opening, open or closing.</summary>
    public IReadOnlyList<WallDoor> Doors => [.. _doors.Values.Where(door => !door.IsShut())];

    /// <summary>Moves the doors on by one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Update()
    {
        foreach (var door in _doors.Values)
            door.Tick();
    }

    /// <summary>Starts a wall's door opening.</summary>
    /// <param name="side">The wall.</param>
    public void Open(WallDoorSide side)
    {
        if (!_doors.TryGetValue(side, out var door))
        {
            var gapLength = ScreenSize.ToPortPixelsFromArcadePixels(WallDoorTuning.GapArcadePixels);
            door = new WallDoor(side, GetRandomCentre(side, gapLength), gapLength, _doorEvents);
            _doors.Add(side, door);
        }

        door.Open();
    }

    /// <summary>Starts a wall's door shutting. A wall whose door has never opened is left as it is.</summary>
    /// <param name="side">The wall.</param>
    public void Close(WallDoorSide side)
    {
        if (_doors.TryGetValue(side, out var door))
            door.Close();
    }

    /// <summary>Gets a random place for the middle of an opening along a wall, keeping the whole opening out of the corners.</summary>
    /// <param name="side">The wall.</param>
    /// <param name="gapLength">How long the opening is, in port pixels.</param>
    private int GetRandomCentre(WallDoorSide side, int gapLength)
    {
        var margin = ScreenSize.ToPortPixelsFromArcadePixels(WallDoorTuning.CornerMarginArcadePixels);
        var isInTopOrBottomWall = side is WallDoorSide.North or WallDoorSide.South;
        var wallStart = _playfieldBounds.Y;
        var wallLength = _playfieldBounds.Height;
        if (isInTopOrBottomWall)
        {
            wallStart = _playfieldBounds.X;
            wallLength = _playfieldBounds.Width;
        }

        var firstCentre = wallStart + margin + (gapLength / 2);
        var centreRange = wallLength - (2 * margin) - gapLength + 1;
        return firstCentre + _random.Next(centreRange);
    }
}
