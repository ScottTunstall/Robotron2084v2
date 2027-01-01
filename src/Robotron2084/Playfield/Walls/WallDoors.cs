using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Walls;

/// <summary>The doors in the playfield's four walls, one to a wall: it opens a wall's door when told, and shuts it when told.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade's playfield has no doors (notes §151, §157).</item>
///         <item>
///             A wall's door is put dead centre of its wall: an east or west door at the middle of the playfield's height, a
///             north or south door at the middle of its width.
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

    /// <summary>Makes the walls' doors, all shut.</summary>
    /// <param name="playfieldBounds">The play area inside the wall, in port pixels.</param>
    /// <param name="doorEvents">Where each door announces that it has opened.</param>
    public WallDoors(Rectangle playfieldBounds, IWallDoorEvents doorEvents)
    {
        _playfieldBounds = playfieldBounds;
        _doorEvents = doorEvents;
    }

    /// <summary>The doors that are not shut: opening, open or closing.</summary>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked on every tick and every draw: LINQ would make an iterator each time, even with every door shut.")]
    public IReadOnlyList<WallDoor> Doors
    {
        get
        {
            // Asked on every tick and every draw, and nearly always with every door shut, when no list is made.
            List<WallDoor>? notShut = null;
            foreach (var door in _doors.Values)
                if (!door.IsShut())
                    (notShut ??= []).Add(door);

            if (notShut is null)
                return [];

            return notShut;
        }
    }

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
            door = new WallDoor(side, GetCentre(side), gapLength, _doorEvents);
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

    /// <summary>Gets the point in a wall, in port pixels, where the middle of its door is, whether or not it has ever opened.</summary>
    /// <param name="side">The wall.</param>
    public IntVector2 GetDoorCentre(WallDoorSide side)
    {
        return side switch
        {
            WallDoorSide.North => new IntVector2(GetCentre(side), _playfieldBounds.Top),
            WallDoorSide.South => new IntVector2(GetCentre(side), _playfieldBounds.Bottom),
            WallDoorSide.West => new IntVector2(_playfieldBounds.Left, GetCentre(side)),
            WallDoorSide.East => new IntVector2(_playfieldBounds.Right, GetCentre(side)),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Not a wall.")
        };
    }

    /// <summary>Gets the middle of a wall, where its door's opening is centred.</summary>
    /// <param name="side">The wall.</param>
    private int GetCentre(WallDoorSide side)
    {
        if (side is WallDoorSide.North or WallDoorSide.South)
            return _playfieldBounds.Center.X;

        return _playfieldBounds.Center.Y;
    }
}
