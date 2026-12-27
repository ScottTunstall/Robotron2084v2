using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Walls;

/// <summary>When the playfield lets the robots a wave holds back in through the doors in its walls, and through which walls.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Port only: the arcade has no doors. A two-player simultaneous wave's doorway strategy holds robots back
///             (<see cref="Spawning.IDoorwaySpawnStrategy" />) and the wave says how many doors open each time
///             (<see cref="WaveParams.Openings" />, notes §157).
///         </item>
///         <item>
///             A release is due when robots are still held back, every door is shut, and the enemies who must die left alive
///             (<see cref="PlayfieldEntities.CountAliveEnemiesWhoMustDie" />) are down to a number picked at random from
///             <see cref="DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease" /> to <see cref="DoorwayTuning.MostEnemiesWhoMustDieLeftForRelease" />.
///             A new number is picked after each release.
///         </item>
///         <item>
///             The walls are picked at random. A door never opens in a wall a living player is within
///             <see cref="WallDoorTuning.PlayerClearanceArcadePixels" /> of: the player is given a chance. Fewer doors open
///             when fewer walls are clear, and none when none is, in which case the release waits.
///         </item>
///         <item>It only answers. The playfield opens the doors (<see cref="WallDoors.Open" />) and then records the release here.</item>
///     </list>
/// </remarks>
public sealed class DoorwayReleaseSchedule
{
    /// <summary>The four walls a door can open in.</summary>
    private static readonly ImmutableArray<WallDoorSide> AllWallDoorSides = [.. Enum.GetValues<WallDoorSide>()];

    private readonly int _doorsPerRelease;
    private readonly Rectangle _playfieldBounds;
    private readonly Random _random;
    private int _enemiesWhoMustDieLeftForRelease;

    /// <summary>Makes the schedule for a wave.</summary>
    /// <param name="playfieldBounds">The play area inside the wall, in port pixels.</param>
    /// <param name="random">
    ///     Where the random numbers come from. They pick the numbers of enemies who must die and the walls. A wave with no doors takes
    ///     none, so it leaves the field's random numbers as they were.
    /// </param>
    /// <param name="doorsPerRelease">How many doors open each time (<see cref="WaveParams.Openings" />).</param>
    public DoorwayReleaseSchedule(Rectangle playfieldBounds, Random random, int doorsPerRelease)
    {
        _playfieldBounds = playfieldBounds;
        _random = random;
        _doorsPerRelease = doorsPerRelease;
        if (doorsPerRelease > 0)
            _enemiesWhoMustDieLeftForRelease = GetRandomEnemiesWhoMustDieLeftForRelease();
    }

    /// <summary>Records that robots have been released, and picks the number of enemies who must die left for the next release.</summary>
    public void RecordRelease()
    {
        _enemiesWhoMustDieLeftForRelease = GetRandomEnemiesWhoMustDieLeftForRelease();
    }

    /// <summary>Says whether robots held back are to be let in now.</summary>
    /// <param name="aliveEnemiesWhoMustDie">The enemies who must die that are alive on the field (<see cref="PlayfieldEntities.CountAliveEnemiesWhoMustDie" />).</param>
    /// <param name="robotsHeldBack">How many robots are still held back.</param>
    /// <param name="doorsNotShut">How many doors are not shut (<see cref="WallDoors.Doors" />).</param>
    public bool IsReleaseDue(int aliveEnemiesWhoMustDie, int robotsHeldBack, int doorsNotShut)
    {
        return _doorsPerRelease > 0 && robotsHeldBack > 0 && doorsNotShut == 0 && aliveEnemiesWhoMustDie <= _enemiesWhoMustDieLeftForRelease;
    }

    /// <summary>
    ///     Gets the walls to open doors in for a release: as many as a release opens, picked at random from the walls no living
    ///     player is near. There are fewer when fewer are clear, and none when none is.
    /// </summary>
    /// <param name="players">The players.</param>
    public IReadOnlyList<WallDoorSide> GetSidesToOpen(PlayerList players)
    {
        var clearWalls = AllWallDoorSides
            .Where(side => !players.HasAliveTouching(GetPlayerClearanceStrip(side)))
            .ToList();
        var sides = new List<WallDoorSide>();
        while (sides.Count < _doorsPerRelease && clearWalls.Count > 0)
        {
            var index = _random.Next(clearWalls.Count);
            sides.Add(clearWalls[index]);
            clearWalls.RemoveAt(index);
        }

        return sides;
    }

    /// <summary>Gets the strip along a wall, inside it, in which a living player stops a door opening in that wall.</summary>
    /// <param name="side">The wall.</param>
    private Rectangle GetPlayerClearanceStrip(WallDoorSide side)
    {
        var depth = ScreenSize.ToPortPixelsFromArcadePixels(WallDoorTuning.PlayerClearanceArcadePixels);
        var bounds = _playfieldBounds;
        return side switch
        {
            WallDoorSide.North => new Rectangle(bounds.X, bounds.Y, bounds.Width, depth),
            WallDoorSide.South => new Rectangle(bounds.X, bounds.Bottom - depth, bounds.Width, depth),
            WallDoorSide.West => new Rectangle(bounds.X, bounds.Y, depth, bounds.Height),
            WallDoorSide.East => new Rectangle(bounds.Right - depth, bounds.Y, depth, bounds.Height),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Not a wall.")
        };
    }

    /// <summary>Gets a number of enemies who must die left, picked at random, at which the next release is due.</summary>
    private int GetRandomEnemiesWhoMustDieLeftForRelease()
    {
        const int range = DoorwayTuning.MostEnemiesWhoMustDieLeftForRelease - DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease + 1;
        return DoorwayTuning.FewestEnemiesWhoMustDieLeftForRelease + _random.Next(range);
    }
}
