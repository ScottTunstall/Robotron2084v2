using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A player touching a family member rescues them. That player scores a bonus that grows with each rescue, and the
///     bonus is shown where the family member stood.
/// </summary>
/// <remarks>
///     Original source: <c>RRG23.ASM</c> <c>COLCHK</c>, and <c>RRH11.ASM</c> <c>HUMKIL</c> for the score shown. The
///     touch leaves <c>PCFLG</c> set, so it is a bonus and no skull, and the player is not harmed. Port only: when both
///     players touch the same family member, player 1 is credited.
/// </remarks>
internal sealed class PlayerRescueRule : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect(ICollisionScene collisionScene, FieldEntities fieldEntities)
    {
        foreach (var familyMember in fieldEntities.FamilyList)
        {
            if (!familyMember.IsGraspable()) continue;

            var rescuer = collisionScene.GetLivingPlayers().FirstOrDefault(player => collisionScene.Touches(player, familyMember));
            if (rescuer is not null) yield return new PlayerRescuedFamilyMemberResult(familyMember, rescuer);
        }
    }
}
