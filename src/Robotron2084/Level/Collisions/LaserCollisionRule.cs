using Robotron2084.Entities.Extensions;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>The player's lasers against every kind of robot. A laser is used up by the first thing it hits.</summary>
/// <remarks>
///     The kinds are tried in <see cref="RobotKinds.All" />'s order, and that order is behaviour, because a laser
///     cannot hit two things in one tick. What a hit does to a robot, the sound it makes and its score all come from the
///     kind's own row.
/// </remarks>
/// <param name="playerLaserSource">Gives the players' lasers in flight.</param>
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="fieldEntities">The lists of robots, one for each kind.</param>
internal sealed class LaserCollisionRule(IPlayerLaserSource playerLaserSource, IContactTest contactTest, FieldEntities fieldEntities) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var robot in RobotKinds.All)
            foreach (var laser in playerLaserSource.GetActiveLasers())
            {
                var target = fieldEntities.FindFirstAlive(robot.Kind, entity => contactTest.Touches(laser, entity));
                if (target is not null) yield return new LaserHitResult(laser, target, robot);
            }
    }
}
