using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A player touching a family member rescues them. That player scores a bonus that grows with each rescue, and the
///     bonus is shown where the family member stood.
/// </summary>
/// <remarks>
///     <para>
///         Original source: <c>RRG23.ASM</c> <c>COLCHK</c>, and <c>RRH11.ASM</c> <c>HUMKIL</c> for the score shown. The
///         touch leaves <c>PCFLG</c> set, so it is a bonus and no skull, and the player is not harmed.
///     </para>
///     <para>
///         Port only: when both players touch the same family member, the player nearer to them is credited. If both are
///         the same distance away, one of the two is picked at random.
///     </para>
///     <para>
///         TODO: a player who is close to a family member that the other player rescued should be marked "DENIED" (denied
///         the points). Not built yet; the user wants to add it later, so remind them each session until it is done.
///     </para>
/// </remarks>
internal sealed class PlayerRescueRule : ICollisionRule
{
    private readonly Random _random;

    /// <summary>Makes the rule with its own source of chance for breaking ties.</summary>
    public PlayerRescueRule()
        : this(new Random())
    {
    }

    /// <summary>Makes the rule with a given source of chance, so a test can decide ties.</summary>
    /// <param name="random">What picks between two players who are the same distance away.</param>
    public PlayerRescueRule(Random random)
    {
        _random = random;
    }

    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect(ICollisionScene collisionScene, FieldEntities fieldEntities)
    {
        foreach (var familyMember in fieldEntities.FamilyList)
        {
            if (!familyMember.IsGraspable()) continue;

            PlayerList touchingPlayers = [.. collisionScene.GetLivingPlayers().Where(player => collisionScene.Touches(player, familyMember))];
            if (touchingPlayers.Count == 0) continue;

            yield return new PlayerRescuedFamilyMemberResult(familyMember, PickRescuer(touchingPlayers.GetNearestPlayers(familyMember.Position)));
        }
    }

    /// <summary>Picks one of the nearest players, by chance when more than one is as near as the others.</summary>
    /// <param name="nearestPlayers">The players nearest the family member. There is at least one.</param>
    private Player PickRescuer(PlayerList nearestPlayers)
    {
        return nearestPlayers.Count == 1 ? nearestPlayers[0] : nearestPlayers[_random.Next(nearestPlayers.Count)];
    }
}
