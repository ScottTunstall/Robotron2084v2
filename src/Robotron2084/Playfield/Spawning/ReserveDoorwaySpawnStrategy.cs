using System.Diagnostics.CodeAnalysis;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Spawning;

/// <summary>
///     Lets the robots a wave holds back (its reserve counts, such as <see cref="WaveParams.GruntReserveCount" />) in through
///     each door that opens, a batch a door, a row at a time.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no doors (notes §157).</item>
///         <item>
///             The wave says how many of each kind are held back. The strategy decides what comes through each door, and
///             knows how each kind is made there (<see cref="Entries" />). Hulks, brains and electrodes are never held back.
///         </item>
///         <item>
///             Each door that opens takes up to <see cref="WaveParams.RobotsPerDoor" /> robots of those still held back,
///             picked at random, each kind as likely as its share of what is left (<see cref="RobotReserve" />).
///         </item>
///         <item>
///             They come through in rows of up to <see cref="DoorwayTuning.RobotsPerRow" />, a row every
///             <see cref="DoorwayTuning.TicksBetweenRows" /> ticks, spread across the opening just inside the wall. They
///             may overlap.
///         </item>
///         <item>
///             A grunt that comes through starts at the wave's slowest, whatever the grunts already on the field have been
///             speeded up to.
///         </item>
///         <item>When a door has let its batch through, it announces it (<see cref="IDoorwayEvents" />).</item>
///     </list>
/// </remarks>
public sealed class ReserveDoorwaySpawnStrategy : IDoorwaySpawnStrategy
{
    /// <summary>The kinds that can come through a door, with how many the wave holds back, their size and how each is made.</summary>
    private static readonly IReadOnlyList<DoorwayEntry> Entries =
    [
        new(EnemyKind.Grunt, static parameters => parameters.GruntReserveCount, CollisionSizes.GruntCollisionSize,
            static (playField, position) =>
                playField.PlayfieldEntities.Grunts.Add(new Grunt(playField.EntityParams, position, playField.WaveParams.GruntMoveDelay))),
        new(EnemyKind.Spheroid, static parameters => parameters.SpheroidReserveCount, CollisionSizes.SpheroidCollisionSize,
            static (playField, position) => playField.PlayfieldEntities.Spheroids.Add(new Spheroid(playField.EntityParams, position,
                playField.WaveParams.MaxEnforcersPerSpheroidX2, playField.WaveParams.SpheroidDropDelay))),
        new(EnemyKind.Quark, static parameters => parameters.QuarkReserveCount, CollisionSizes.QuarkCollisionSize,
            static (playField, position) => playField.PlayfieldEntities.Quarks.Add(new Quark(playField.EntityParams, position,
                new QuarkWaveParams(playField.WaveParams.MaxTanksPerQuarkX2, playField.WaveParams.QuarkDropDelay,
                    playField.WaveParams.QuarkMaxSpeed)))),
        new(EnemyKind.Tank, static parameters => parameters.TankReserveCount, CollisionSizes.TankCollisionSize,
            static (playField, position) =>
                playField.PlayfieldEntities.Tanks.Add(new Tank(playField.EntityParams, position, playField.WaveParams.TankFireDelay, true))),
        new(EnemyKind.BerzerkRobot, static parameters => parameters.BerzerkRobotReserveCount, CollisionSizes.BerzerkRobotCollisionSize,
            static (playField, position) =>
                playField.PlayfieldEntities.BerzerkRobots.Add(new BerzerkRobot(playField.EntityParams, position)))
    ];

    private readonly List<DoorwayBatch> _doorways = [];
    private readonly IDoorwayEvents _doorwayEvents;
    private readonly PlayField _playField;
    private readonly Random _random;
    private readonly RobotReserve _reserve;
    private readonly int _robotsPerDoor;

    /// <summary>Makes the strategy for a playfield, holding back the robots the wave's reserve counts say.</summary>
    /// <param name="playField">The field the robots come on to.</param>
    /// <param name="waveParams">The wave. Its reserve counts say how many of each kind are held back.</param>
    /// <param name="random">Where the random numbers come from. They pick each batch.</param>
    /// <param name="doorwayEvents">Where it announces that a door has let its batch through.</param>
    public ReserveDoorwaySpawnStrategy(PlayField playField, WaveParams waveParams, Random random, IDoorwayEvents doorwayEvents)
    {
        _playField = playField;
        _reserve = new RobotReserve(CreateCounts(waveParams));
        _robotsPerDoor = waveParams.RobotsPerDoor;
        _random = random;
        _doorwayEvents = doorwayEvents;
    }

    /// <inheritdoc />
    public void Admit(WallDoor door)
    {
        var robots = _reserve.GetRandomBatch(_robotsPerDoor, _random);
        _reserve.Remove(robots);
        _doorways.Add(new DoorwayBatch(door, robots, DoorwayTuning.TicksBetweenRows));
    }

    /// <inheritdoc />
    public int CountRobotsWaiting()
    {
        var count = _reserve.GetTotal();
        foreach (var doorway in _doorways)
            count += doorway.CountRobotsToCome();

        return count;
    }

    /// <inheritdoc />
    public int CountRobotsWaiting(EnemyKind kind)
    {
        return _reserve.GetCounts().GetValueOrDefault(kind) + _doorways.Sum(doorway => doorway.CountRobotsToCome(kind));
    }

    /// <inheritdoc />
    public void Update()
    {
        foreach (var doorway in _doorways)
        {
            doorway.Tick();
            LetTheNextRowThroughWhenDue(doorway);
        }

        ReportFinishedDoorways();
    }

    /// <summary>Takes out the doorways that have let all their robots through, and then reports each, in order.</summary>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Runs on every tick: LINQ would make an iterator each time, even when no doorway has finished.")]
    private void ReportFinishedDoorways()
    {
        // A loop, not LINQ: this is asked on every tick, and a list is made only when a doorway has finished.
        List<DoorwayBatch>? finished = null;
        foreach (var doorway in _doorways)
            if (doorway.HasLetAllThrough())
                (finished ??= []).Add(doorway);

        if (finished is null)
            return;

        _doorways.RemoveAll(doorway => doorway.HasLetAllThrough());
        foreach (var doorway in finished)
            _doorwayEvents.RaiseDoorwayFinished(doorway.Door);
    }

    /// <summary>Makes the counts of the robots held back: the wave's reserve count of each kind in the list.</summary>
    /// <param name="waveParams">The wave.</param>
    private static Dictionary<EnemyKind, int> CreateCounts(WaveParams waveParams)
    {
        return Entries.ToDictionary(entry => entry.Kind, entry => entry.ReserveCount(waveParams));
    }

    /// <summary>Finds a kind's entry in the list.</summary>
    /// <param name="kind">The kind. It must be in the list.</param>
    private static DoorwayEntry GetEntry(EnemyKind kind)
    {
        return Entries.Single(entry => entry.Kind == kind);
    }

    /// <summary>Lets a door's next row of robots through, when it is due.</summary>
    /// <param name="doorwayBatch">The door and its robots still to come.</param>
    private void LetTheNextRowThroughWhenDue(DoorwayBatch doorwayBatch)
    {
        if (!doorwayBatch.IsRowDue())
            return;

        var row = doorwayBatch.GetNextRow(DoorwayTuning.RobotsPerRow);
        for (var lane = 0; lane < row.Count; lane++)
            GetEntry(row[lane]).Spawn(_playField, GetPlace(doorwayBatch.Door, row[lane], lane, row.Count));

        doorwayBatch.RecordRow(row.Count);
    }

    /// <summary>
    ///     Gets where a robot's top-left corner goes when it comes through a door: just inside the wall, in its place across
    ///     the opening.
    /// </summary>
    /// <param name="door">The door.</param>
    /// <param name="kind">The robot's kind, whose size keeps it inside the wall.</param>
    /// <param name="lane">Which place across the opening, counted from 0.</param>
    /// <param name="lanes">How many robots are in the row, spread evenly across the opening.</param>
    private IntVector2 GetPlace(WallDoor door, EnemyKind kind, int lane, int lanes)
    {
        var (arcadeWidth, arcadeHeight) = GetEntry(kind).ArcadeSize;
        var width = ScreenSize.ToPortPixelsFromArcadePixels(arcadeWidth);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(arcadeHeight);
        var sizeAlong = height;
        if (door.Side is WallDoorSide.North or WallDoorSide.South)
            sizeAlong = width;

        var laneCentre = door.Centre + ((((2 * lane) + 1) - lanes) * door.GapLength / (2 * lanes));
        var alongTheWall = laneCentre - (sizeAlong / 2);
        var bounds = _playField.GetPlayfieldBounds();

        return door.Side switch
        {
            WallDoorSide.North => new IntVector2(alongTheWall, bounds.Y),
            WallDoorSide.South => new IntVector2(alongTheWall, bounds.Bottom - height),
            WallDoorSide.West => new IntVector2(bounds.X, alongTheWall),
            WallDoorSide.East => new IntVector2(bounds.Right - width, alongTheWall),
            _ => throw new ArgumentOutOfRangeException(nameof(door), door.Side, "The door is not in a wall.")
        };
    }
}
