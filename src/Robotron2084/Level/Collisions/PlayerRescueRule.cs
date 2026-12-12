using Robotron2084.Core.Models;
using Robotron2084.Entities;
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

            var touchingPlayers = collisionScene.GetLivingPlayers().Where(player => collisionScene.Touches(player, familyMember)).ToArray();
            if (touchingPlayers.Length == 0) continue;

            yield return new PlayerRescuedFamilyMemberResult(familyMember, PickRescuer(touchingPlayers, familyMember.Position));
        }
    }

    /// <summary>Picks the touching player nearest the family member, and chooses by chance when more than one is nearest.</summary>
    /// <param name="touchingPlayers">The players touching the family member. There is at least one.</param>
    /// <param name="familyMemberPosition">Where the family member is.</param>
    private Player PickRescuer(Player[] touchingPlayers, IntVector2 familyMemberPosition)
    {
        var nearestDistance = touchingPlayers.Min(player => IntVector2.ComputeDistanceSquared(player.Position, familyMemberPosition));
        var nearestPlayers = touchingPlayers
            .Where(player => IntVector2.ComputeDistanceSquared(player.Position, familyMemberPosition) == nearestDistance)
            .ToArray();

        return nearestPlayers.Length == 1 ? nearestPlayers[0] : nearestPlayers[_random.Next(nearestPlayers.Length)];
    }
}
