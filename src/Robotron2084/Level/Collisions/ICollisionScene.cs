using Robotron2084.Entities;

namespace Robotron2084.Level.Collisions;

/// <summary>Questions about the field. None of them change it.</summary>
internal interface ICollisionScene
{
    /// <summary>Lists the players' lasers that are in flight.</summary>
    IEnumerable<PlayerLaser> GetActiveLasers();

    /// <summary>Lists the players who are alive.</summary>
    IEnumerable<Player> GetLivingPlayers();

    /// <summary>Lists the players who can be killed just now: alive and not invincible.</summary>
    IEnumerable<Player> GetPlayersThatCanBeHurt();

    /// <summary>Lists the players who are alive and protected after a death.</summary>
    IEnumerable<Player> GetProtectedPlayers();

    /// <summary>Says whether the robots must stand still just now.</summary>
    bool RobotsFrozen();

    /// <summary>Says whether two entities are touching.</summary>
    /// <param name="firstEntity">One entity.</param>
    /// <param name="secondEntity">The other entity.</param>
    bool Touches(IEntity firstEntity, IEntity secondEntity);
}
