using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Collections;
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
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="players">The players.</param>
/// <param name="fieldEntities">The lists of robots, one for each kind.</param>
internal sealed class ProtectedPlayerContactRule(IContactTest contactTest, PlayerList players, FieldEntities fieldEntities) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var player in players.GetProtectedPlayers())
            foreach (var robot in RobotKinds.GetKindsThatDieTouchingProtectedPlayer())
                foreach (var touched in fieldEntities.GetAlive(robot.Kind, entity => contactTest.Touches(player, entity)))
                    yield return new RobotTouchedProtectedPlayerResult(touched, robot, player);
    }
}
