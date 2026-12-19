namespace Robotron2084.Entities.Collisions;

/// <summary>Says whether the robots must stand still just now, such as at the start of a wave or while the player dies.</summary>
internal interface IRobotFreeze
{
    /// <summary>Says whether the robots must stand still just now.</summary>
    bool RobotsFrozen();
}
