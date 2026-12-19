using Robotron2084.Entities.Models;
using Robotron2084.Playfield.Walls;

namespace Robotron2084.Playfield.Spawning;

/// <summary>
///     What comes through a door in the playfield's wall once it has opened, and when (port only, notes §157). The playfield
///     hands it each door that opens, and it announces when a door has let everything through
///     (<see cref="IDoorwayEvents" />).
/// </summary>
public interface IDoorwaySpawnStrategy
{
    /// <summary>Starts letting robots through a door that has just opened.</summary>
    /// <param name="door">The door.</param>
    void Admit(WallDoor door);

    /// <summary>
    ///     Counts the robots still waiting to come through a door: those held back, and those a door has taken that have
    ///     not come through it yet. The wave is not won while any are waiting.
    /// </summary>
    int CountRobotsWaiting();

    /// <summary>Counts the robots of one kind still waiting to come through a door, as <see cref="CountRobotsWaiting()" /> does.</summary>
    /// <param name="kind">The kind.</param>
    int CountRobotsWaiting(EnemyKind kind);

    /// <summary>Moves on by one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, letting through what is due.</summary>
    void Update();
}
