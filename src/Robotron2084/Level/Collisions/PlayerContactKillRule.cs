using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Collections;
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
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="players">The players.</param>
/// <param name="fieldEntities">The lists of robots and shots, one for each kind.</param>
internal sealed class PlayerContactKillRule(IContactTest contactTest, PlayerList players, FieldEntities fieldEntities) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var player in players.GetPlayersThatCanBeHurt())
        {
            var touched = FindDeadlyThingTouching(player);
            if (touched is not null) yield return new PlayerTouchedDeadThingResult(touched, player);
        }
    }

    /// <summary>Finds the first deadly thing, in the arcade's order of kinds, that is touching a player.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The thing touched, or null when nothing deadly touches them.</returns>
    private IEntity? FindDeadlyThingTouching(Player player)
    {
        return RobotKinds.GetKindsThatKillPlayerOnContact()
            .Select(robot => fieldEntities.FindFirstAlive(robot.Kind, entity => contactTest.Touches(player, entity)))
            .FirstOrDefault(touched => touched is not null);
    }
}
