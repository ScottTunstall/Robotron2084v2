using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Models;
using Robotron2084.Level.Models;
using Robotron2084.Level.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Level.Spawning;

/// <summary>
///     Lets the robots a wave holds back (its reserve counts, such as <see cref="WaveParams.GruntReserveCount" />) in through
///     each door that opens, a batch a door, a row at a time.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no doors (notes §157).</item>
///         <item>
///             The wave says how many of each kind are held back. The strategy decides what comes through each door, and
///             knows how each kind is made there (<see cref="Entries" />). Hulks and electrodes are never held back.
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
        new(RobotKind.Grunt, static parameters => parameters.GruntReserveCount, CollisionSizes.GruntCollisionSize,
            static (playField, position) =>
                playField.FieldEntities.Grunts.Add(new Grunt(playField.EntityParams, position, playField.WaveParams.GruntMoveDelay))),
        new(RobotKind.Spheroid, static parameters => parameters.SpheroidReserveCount, CollisionSizes.SpheroidCollisionSize,
            static (playField, position) => playField.FieldEntities.Spheroids.Add(new Spheroid(playField.EntityParams, position,
                playField.WaveParams.MaxDropsX2, playField.WaveParams.SpheroidDropDelay))),
        new(RobotKind.Quark, static parameters => parameters.QuarkReserveCount, CollisionSizes.QuarkCollisionSize,
            static (playField, position) => playField.FieldEntities.Quarks.Add(new Quark(playField.EntityParams, position,
                new QuarkWaveParams(playField.WaveParams.MaxDropsX2, playField.WaveParams.QuarkDropDelay,
                    playField.WaveParams.QuarkMaxSpeed)))),
        new(RobotKind.Tank, static parameters => parameters.TankReserveCount, CollisionSizes.TankCollisionSize,
            static (playField, position) =>
                playField.FieldEntities.Tanks.Add(new Tank(playField.EntityParams, position, playField.WaveParams.TankFireDelay, true))),
        new(RobotKind.Brain, static parameters => parameters.BrainReserveCount, CollisionSizes.BrainCollisionSize,
            static (playField, position) => playField.FieldEntities.Brains.Add(new Brain(playField.EntityParams, position,
                new BrainWaveParams(playField.WaveParams.BrainBeatWaitArcadeFrames, playField.WaveParams.BrainFireDelay),
                playField.FieldEntities.FamilyList.GetNearestSlot(position)))),
        new(RobotKind.BerzerkRobot, static parameters => parameters.BerzerkRobotReserveCount, CollisionSizes.BerzerkRobotCollisionSize,
            static (playField, position) =>
                playField.FieldEntities.BerzerkRobots.Add(new BerzerkRobot(playField.EntityParams, position)))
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
        return _reserve.GetTotal() + _doorways.Sum(doorway => doorway.CountRobotsToCome());
    }

    /// <inheritdoc />
    public int CountRobotsWaiting(RobotKind kind)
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

        DoorwayBatch[] finished = [.. _doorways.Where(doorway => doorway.HasLetAllThrough())];
        _doorways.RemoveAll(doorway => doorway.HasLetAllThrough());
        foreach (var doorway in finished)
            _doorwayEvents.RaiseDoorwayFinished(doorway.Door);
    }

    /// <summary>Makes the counts of the robots held back: the wave's reserve count of each kind in the list.</summary>
    /// <param name="waveParams">The wave.</param>
    private static Dictionary<RobotKind, int> CreateCounts(WaveParams waveParams)
    {
        return Entries.ToDictionary(entry => entry.Kind, entry => entry.ReserveCount(waveParams));
    }

    /// <summary>Finds a kind's entry in the list.</summary>
    /// <param name="kind">The kind. It must be in the list.</param>
    private static DoorwayEntry GetEntry(RobotKind kind)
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
    private IntVector2 GetPlace(WallDoor door, RobotKind kind, int lane, int lanes)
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
            _ => new IntVector2(bounds.Right - width, alongTheWall)
        };
    }
}
