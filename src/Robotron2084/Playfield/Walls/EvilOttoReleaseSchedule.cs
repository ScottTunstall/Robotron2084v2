using System.Collections.Immutable;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Walls;

/// <summary>When the EvilOttos come in to hurry the players up, and through which wall. Port only (notes §167).</summary>
/// <remarks>
///     <list type="bullet">
///         <item>It only answers. <see cref="WallDoorways" /> opens the door.</item>
///         <item>
///             They come a random time after the last robot was killed, from <see cref="EvilOttoTuning.MinReleaseDelayTicks" /> to
///             <see cref="EvilOttoTuning.MaxReleaseDelayTicks" />. Each kill starts the wait again with a new random time, and the first
///             wait starts with the wave.
///         </item>
///     </list>
/// </remarks>
internal sealed class EvilOttoReleaseSchedule : IGameEventListener
{
    /// <summary>The four walls a door can open in.</summary>
    private static readonly ImmutableArray<WallDoorSide> AllWallDoorSides = [.. Enum.GetValues<WallDoorSide>()];

    /// <summary>The kinds of enemy that are not robots, so that destroying one does not start the wait again.</summary>
    private static readonly ImmutableArray<EnemyKind> KindsThatAreNotRobots =
        [EnemyKind.Electrode, EnemyKind.IndestructibleElectrode, EnemyKind.Spark, EnemyKind.TankShell, EnemyKind.CruiseMissile];

    private readonly PlayField _playField;
    private readonly Random _random;
    private readonly WallDoors _wallDoors;

    /// <summary>How many ticks of the wait since the last robot was killed are left.</summary>
    private int _releaseDelayTicksRemaining;

    /// <summary>Makes the schedule for a wave.</summary>
    /// <param name="playField">The playfield the EvilOttos come on to.</param>
    /// <param name="wallDoors">The doors they can come through.</param>
    /// <param name="random">
    ///     Where the random waits come from. A wave with no EvilOttos takes none, so it leaves the playfield's random numbers as they were.
    /// </param>
    public EvilOttoReleaseSchedule(PlayField playField, WallDoors wallDoors, Random random)
    {
        _playField = playField;
        _wallDoors = wallDoors;
        _random = random;
        RestartReleaseDelay();
    }

    /// <summary>Counts one tick of the wait since the last robot was killed.</summary>
    public void Update()
    {
        if (_releaseDelayTicksRemaining > 0)
            _releaseDelayTicksRemaining--;
    }

    /// <summary>Starts the wait again when a robot has been killed.</summary>
    /// <param name="gameEvent">What happened on the playfield.</param>
    public void Handle(GameEvent gameEvent)
    {
        if (IsRobotKilled(gameEvent))
            RestartReleaseDelay();
    }

    /// <summary>
    ///     Says whether the EvilOttos are due: the wave has them (<see cref="WaveParams.EnableEvilOttos" />), the wait since the last
    ///     robot was killed is over, no grunt or brain is alive, there are no more than
    ///     <see cref="EvilOttoTuning.MostRobotsLeftForRelease" /> robots that can be killed, and there is a living player none is chasing.
    /// </summary>
    public bool IsReleaseDue()
    {
        if (!_playField.WaveParams.EnableEvilOttos || _releaseDelayTicksRemaining > 0)
            return false;

        var playfieldEntities = _playField.PlayfieldEntities;
        return playfieldEntities.Grunts.CountAlive() == 0 &&
               playfieldEntities.Brains.CountAlive() == 0 &&
               playfieldEntities.CountAliveRobotsThatCanBeKilled() <= EvilOttoTuning.MostRobotsLeftForRelease &&
               _playField.MidWaveSpawners.EvilOttoSpawner.GetPlayersNotChased().Count > 0;
    }

    /// <summary>
    ///     Gets the wall whose door is furthest from the players, so that nobody has an EvilOtto come in next to them. With two
    ///     players it is the door whose nearer player is the furthest away.
    /// </summary>
    /// <param name="players">The living players. There must be at least one.</param>
    public WallDoorSide GetSideFurthestFromPlayers(PlayerList players)
    {
        return AllWallDoorSides.MaxBy(side => GetDistanceSquaredToNearestPlayer(_wallDoors.GetDoorCentre(side), players));
    }

    /// <summary>Says whether an event is a robot's death. An electrode and an enemy shot are not robots.</summary>
    /// <param name="gameEvent">What happened.</param>
    private static bool IsRobotKilled(GameEvent gameEvent)
    {
        return gameEvent.Kind == GameEventKind.GorfKilled ||
               (gameEvent is { Kind: GameEventKind.EnemyKilled, Enemy: { } enemyKind } && !KindsThatAreNotRobots.Contains(enemyKind));
    }

    /// <summary>Gets how far a place is from the player nearest to it, squared.</summary>
    /// <param name="place">The place, in port pixels.</param>
    /// <param name="players">The players.</param>
    private static long GetDistanceSquaredToNearestPlayer(IntVector2 place, PlayerList players)
    {
        return players.Min(player =>
        {
            var playerCentre = player.GetBounds().Center;
            return IntVector2.ComputeDistanceSquared(place, new IntVector2(playerCentre.X, playerCentre.Y));
        });
    }

    /// <summary>Starts the wait again with a new time, picked at random. A wave with no EvilOttos has no wait.</summary>
    private void RestartReleaseDelay()
    {
        if (_playField.WaveParams.EnableEvilOttos)
            _releaseDelayTicksRemaining = _random.Next(EvilOttoTuning.MinReleaseDelayTicks, EvilOttoTuning.MaxReleaseDelayTicks + 1);
    }
}
