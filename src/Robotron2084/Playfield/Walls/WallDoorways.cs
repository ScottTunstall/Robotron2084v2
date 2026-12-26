using System.Diagnostics;
using Robotron2084.Entities;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Walls;

/// <summary>The way into the playfield through its walls: when doors open, which robots come through them, and when they shut (notes §157).</summary>
/// <remarks>
///     It passes word between its parts. The schedule says when doors are due, the doors say when they have opened, and the
///     spawn strategy says when everything that was coming through one has come through.
/// </remarks>
internal sealed class WallDoorways : IWallDoorEvents, IDoorwayEvents, IGameEventListener
{
    /// <summary>When the EvilOttos come in, and through which wall.</summary>
    private readonly EvilOttoReleaseSchedule _evilOttoReleaseSchedule;

    /// <summary>When the robots held back are let in through the doors, and through which walls.</summary>
    private readonly DoorwayReleaseSchedule _doorwayReleaseSchedule;

    /// <summary>What comes through a door in the wall once it has opened.</summary>
    private readonly IDoorwaySpawnStrategy _doorwaySpawnStrategy;

    private readonly PlayField _playField;
    private readonly TerminatorDoorways _terminatorDoorways;
    private readonly WallDoors _wallDoors;

    /// <summary>The wall whose door was opened for the EvilOttos, until that door has shut; null when there is none.</summary>
    private WallDoorSide? _evilOttoDoorSide;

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
        _evilOttoReleaseSchedule = new EvilOttoReleaseSchedule(playField, _wallDoors, random);
        _terminatorDoorways = new TerminatorDoorways(playField, _wallDoors, random);
    }

    /// <summary>The doors that are not shut.</summary>
    public IReadOnlyList<WallDoor> Doors => _wallDoors.Doors;

    /// <summary>Moves the doors on by one tick, lets through the robots whose turn it is, and opens more doors when they are due.</summary>
    public void Update()
    {
        _wallDoors.Update();
        _doorwaySpawnStrategy.Update();
        _evilOttoReleaseSchedule.Update();
        _terminatorDoorways.Update();
        ReleaseHeldBackRobotsWhenDue();
        ReleaseEvilOttosWhenDue();
    }

    /// <summary>Tells the EvilOttos' schedule what has happened on the playfield.</summary>
    /// <param name="gameEvent">What happened.</param>
    public void Handle(GameEvent gameEvent)
    {
        _evilOttoReleaseSchedule.Handle(gameEvent);
    }

    /// <summary>
    ///     Says whether every robot held back has come in and every door opened for them has shut. A door opened for the
    ///     EvilOttos does not count: they never have to be killed, so the wave does not wait for them.
    /// </summary>
    public bool AreAllDone()
    {
        return CountRobotsWaiting() == 0 && _wallDoors.Doors.All(door => door.Side == _evilOttoDoorSide);
    }

    /// <summary>Counts the robots still waiting to come through the doors, even those a door has taken.</summary>
    public int CountRobotsWaiting()
    {
        return _doorwaySpawnStrategy.CountRobotsWaiting() + _terminatorDoorways.CountRobotsWaiting();
    }

    /// <summary>
    ///     Gets a wave's parameters with the robots still waiting to come through the doors, even those a door had taken,
    ///     held back again. Everyone left in a Terminator wave is to come in again.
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
            BerzerkRobotReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.BerzerkRobot),
            TerminatorWave = _terminatorDoorways.GetTerminatorWaveForNextLife()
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

    /// <summary>
    ///     Opens the door furthest from the players for the EvilOttos, when their schedule says they are due. They wait until every robot
    ///     held back has come in and every door has shut.
    /// </summary>
    /// <remarks>
    ///     The game only does this when it is built with the <c>OTTO</c> compilation flag (D-120). Without the flag, the compiler leaves
    ///     out the call, and no EvilOtto comes in.
    /// </remarks>
    [Conditional("OTTO")]
    private void ReleaseEvilOttosWhenDue()
    {
        if (_wallDoors.Doors.Count > 0)
            return;

        _evilOttoDoorSide = null;
        if (CountRobotsWaiting() > 0 || !_evilOttoReleaseSchedule.IsReleaseDue())
            return;

        var side = _evilOttoReleaseSchedule.GetSideFurthestFromPlayers(_playField.Players.GetAlivePlayers());
        _evilOttoDoorSide = side;
        _wallDoors.Open(side);
    }

    /// <summary>Everything that was coming through a door has come through: the wall is told to shut it.</summary>
    /// <param name="door">The door.</param>
    void IDoorwayEvents.RaiseDoorwayFinished(WallDoor door)
    {
        _wallDoors.Close(door.Side);
    }

    /// <summary>
    ///     A door in the wall has opened. The EvilOttos come through a door that was opened for them, and it is told to shut. The robots
    ///     of a Terminator wave come through theirs. For any other door, the doorway spawn strategy decides what comes through it.
    /// </summary>
    /// <param name="door">The door.</param>
    void IWallDoorEvents.RaiseDoorOpened(WallDoor door)
    {
        if (door.Side == _evilOttoDoorSide)
        {
            _playField.MidWaveSpawners.EvilOttoSpawner.Spawn(door);
            _wallDoors.Close(door.Side);
            return;
        }

        if (_terminatorDoorways.IsForTerminatorWave(door))
        {
            _terminatorDoorways.Admit(door);
            return;
        }

        _doorwaySpawnStrategy.Admit(door);
    }
}
