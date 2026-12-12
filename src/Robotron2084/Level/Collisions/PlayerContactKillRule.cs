using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level.Collisions.Models;
using Robotron2084.Level.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A player touching anything that is deadly to touch: the walking robots and every enemy shot. Only the player
///     dies.
/// </summary>
/// <remarks>
///     Which kinds are deadly comes from <see cref="RobotKindRow.KillsPlayerOnContact" />. The thing touched is not
///     removed; only a laser removes a shot. Each player who can be hurt is tested in turn, and is killed by the first
///     deadly thing found touching them.
/// </remarks>
internal sealed class PlayerContactKillRule : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect(ICollisionScene collisionScene, FieldEntities fieldEntities)
    {
        foreach (var player in collisionScene.GetPlayersThatCanBeHurt().ToList())
        {
            var touched = FindDeadlyThingTouching(collisionScene, fieldEntities, player);
            if (touched is not null) yield return new PlayerTouchedDeadThingResult(touched, player);
        }
    }

    /// <summary>Finds the first deadly thing, in the arcade's order of kinds, that is touching a player.</summary>
    /// <param name="collisionScene">The field's questions.</param>
    /// <param name="fieldEntities">Everything on the field.</param>
    /// <param name="player">The player.</param>
    /// <returns>The thing touched, or null when nothing deadly touches them.</returns>
    private static IEntity? FindDeadlyThingTouching(ICollisionScene collisionScene, FieldEntities fieldEntities, Player player)
    {
        return RobotKinds.All.Where(kind => kind.KillsPlayerOnContact)
            .Select(robot => fieldEntities.GetList(robot.Kind).FieldEntities
                .FirstOrDefault(entity => entity.IsAlive() && collisionScene.Touches(player, entity)))
            .FirstOrDefault(touched => touched is not null);
    }
}
