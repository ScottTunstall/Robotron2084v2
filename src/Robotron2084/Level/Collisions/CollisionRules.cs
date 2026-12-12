using Robotron2084.Entities.Collections;

namespace Robotron2084.Level.Collisions;

/// <summary>Every collision rule, in the order the arcade applies them.</summary>
/// <remarks>
///     The order is behaviour: a laser is spent on the first thing it meets, and the player's death is checked before a
///     rescue. Lasers against the wall are not here: a laser tests the wall itself as it moves. No rule makes a spheroid,
///     an enforcer, a quark or a tank fatal to touch; they harm the player only through what they drop and fire.
/// </remarks>
internal static class CollisionRules
{
    /// <summary>Makes the rules for one field, first to last, each given only what it reads.</summary>
    /// <param name="fieldEntities">Everything on the field apart from the players.</param>
    /// <param name="players">The players.</param>
    /// <param name="contactTest">Says whether two things touch.</param>
    /// <param name="playerLaserSource">Gives the players' lasers in flight.</param>
    /// <param name="robotFreeze">Says whether the robots are held still.</param>
    /// <param name="random">Breaks a tie when both players reach a family member at once.</param>
    public static IReadOnlyList<ICollisionRule> CreateInArcadeOrder(
        FieldEntities fieldEntities,
        PlayerList players,
        IContactTest contactTest,
        IPlayerLaserSource playerLaserSource,
        IRobotFreeze robotFreeze,
        Random random)
    {
        return
        [
            new LaserCollisionRule(playerLaserSource, contactTest, fieldEntities),
            new RobotVsElectrodeCollisionRule(contactTest, fieldEntities.Grunts, fieldEntities.BerzerkRobots, fieldEntities.Hulks,
                fieldEntities.Electrodes),
            new PlayerVsElectrodeCollisionRule(contactTest, players, fieldEntities.Electrodes),
            new ProtectedPlayerContactRule(contactTest, players, fieldEntities),
            new PlayerContactKillRule(contactTest, players, fieldEntities),
            new BrainVictimReleaseRule(fieldEntities.Brains),
            new BrainCatchRule(robotFreeze, fieldEntities.Brains),
            new HulkVsFamilyMemberCollisionRule(robotFreeze, contactTest, fieldEntities.Hulks, fieldEntities.FamilyList),
            new PlayerRescueRule(random, contactTest, players, fieldEntities.FamilyList)
        ];
    }
}
