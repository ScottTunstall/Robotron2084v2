using Robotron2084.Entities.Extensions;
using Robotron2084.Level.Collisions.Models;
using Robotron2084.Level.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A robot or an electrode touching a player who is protected after a death. It dies; the player is not harmed.
/// </summary>
/// <remarks>
///     Port only. Which kinds die comes from <see cref="RobotKindRow.DiesTouchingProtectedPlayer" />: every kind apart
///     from the hulk and the enemy shots, which pass through a protected player harmlessly.
/// </remarks>
internal sealed class ProtectedPlayerContactRule : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect(ICollisionScene collisionScene, FieldEntities fieldEntities)
    {
        foreach (var player in collisionScene.GetProtectedPlayers().ToList())
            foreach (var robot in RobotKinds.All.Where(kind => kind.DiesTouchingProtectedPlayer))
                foreach (var touched in fieldEntities.GetList(robot.Kind).FieldEntities
                             .Where(entity => entity.IsAlive() && collisionScene.Touches(player, entity)).ToList())
                    yield return new RobotTouchedProtectedPlayerResult(touched, robot, player);
    }
}
