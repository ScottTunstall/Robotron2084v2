using Robotron2084.Entities.Models;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Walls;

/// <summary>The way into the playfield through its walls: when doors open, which robots come through them, and when they shut (notes §157).</summary>
/// <remarks>
///     It passes word between its parts. The schedule says when doors are due, the doors say when they have opened, and the
///     spawn strategy says when everything that was coming through one has come through.
/// </remarks>
internal sealed class WallDoorways : IWallDoorEvents, IDoorwayEvents
{
    /// <summary>When the robots held back are let in through the doors, and through which walls.</summary>
    private readonly DoorwayReleaseSchedule _doorwayReleaseSchedule;

    /// <summary>What comes through a door in the wall once it has opened.</summary>
    private readonly IDoorwaySpawnStrategy _doorwaySpawnStrategy;

    private readonly PlayField _playField;
    private readonly WallDoors _wallDoors;

    /// <summary>Makes the doorways of one wave, every one of them shut.</summary>
    /// <param name="playField">The playfield the robots come on to.</param>
    /// <param name="random">The playfield's random source.</param>
    public WallDoorways(PlayField playField, Random random)
    {
        _playField = playField;
        var waveParams = playField.WaveParams;
        var bounds = playField.GetPlayfieldBounds();
        _wallDoors = new WallDoors(bounds, this);
        _doorwaySpawnStrategy = new ReserveDoorwaySpawnStrategy(playField, waveParams, random, this);
        _doorwayReleaseSchedule = new DoorwayReleaseSchedule(bounds, random, waveParams.Openings);
    }

    /// <summary>The doors that are not shut.</summary>
    public IReadOnlyList<WallDoor> Doors => _wallDoors.Doors;

    /// <summary>Moves the doors on by one tick, lets through the robots whose turn it is, and opens more doors when they are due.</summary>
    public void Update()
    {
        _wallDoors.Update();
        _doorwaySpawnStrategy.Update();
        ReleaseHeldBackRobotsWhenDue();
    }

    /// <summary>Says whether every robot held back has come in and every door has shut.</summary>
    public bool AreAllDone()
    {
        return _doorwaySpawnStrategy.CountRobotsWaiting() == 0 && _wallDoors.Doors.Count == 0;
    }

    /// <summary>
    ///     Gets a wave's parameters with the robots still waiting to come through the doors, even those a door had taken,
    ///     held back again.
    /// </summary>
    /// <param name="waveParams">The wave.</param>
    public WaveParams GetWaveParamsWithRobotsHeldBack(WaveParams waveParams)
    {
        return waveParams with
        {
            GruntReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Grunt),
            SpheroidReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Spheroid),
            QuarkReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Quark),
            TankReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Tank),
            BerzerkRobotReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.BerzerkRobot)
        };
    }

    /// <summary>
    ///     Opens doors in the walls the schedule picks, when it says the robots held back are due to come in. Each door,
    ///     once open, lets a batch of them through.
    /// </summary>
    private void ReleaseHeldBackRobotsWhenDue()
    {
        var aliveEnemiesWhoMustDie = _playField.PlayfieldEntities.CountAliveEnemiesWhoMustDie();
        if (!_doorwayReleaseSchedule.IsReleaseDue(aliveEnemiesWhoMustDie, _doorwaySpawnStrategy.CountRobotsWaiting(), _wallDoors.Doors.Count))
            return;

        var sides = _doorwayReleaseSchedule.GetSidesToOpen(_playField.Players);
        if (sides.Count == 0)
            return;

        foreach (var side in sides)
            _wallDoors.Open(side);

        _doorwayReleaseSchedule.RecordRelease();
    }

    /// <summary>Everything that was coming through a door has come through: the wall is told to shut it.</summary>
    /// <param name="door">The door.</param>
    void IDoorwayEvents.RaiseDoorwayFinished(WallDoor door)
    {
        _wallDoors.Close(door.Side);
    }

    /// <summary>A door in the wall has opened: the doorway spawn strategy decides what comes through it.</summary>
    /// <param name="door">The door.</param>
    void IWallDoorEvents.RaiseDoorOpened(WallDoor door)
    {
        _doorwaySpawnStrategy.Admit(door);
    }
}
