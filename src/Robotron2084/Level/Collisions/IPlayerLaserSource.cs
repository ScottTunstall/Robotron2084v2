using Robotron2084.Entities;

namespace Robotron2084.Level.Collisions;

/// <summary>Gives the players' lasers that are in flight.</summary>
internal interface IPlayerLaserSource
{
    /// <summary>Lists the players' lasers that are in flight.</summary>
    IEnumerable<PlayerLaser> GetActiveLasers();
}
