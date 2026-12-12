using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>A hulk walking onto a family member. The family member dies at once and leaves a skull.</summary>
/// <remarks>
///     Original source: <c>RRH11.ASM</c> <c>HULK</c>, the only robot whose collision check walks the family list,
///     and <c>HUMKIL</c> for the skull and the sound. No hulk kills anyone while the robots are held still.
/// </remarks>
/// <param name="robotFreeze">Says whether the robots are held still.</param>
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="hulks">The hulks.</param>
/// <param name="familyList">The family.</param>
internal sealed class HulkVsFamilyMemberCollisionRule(IRobotFreeze robotFreeze, IContactTest contactTest, HulkList hulks, FamilyList familyList)
    : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        if (robotFreeze.RobotsFrozen()) yield break;

        foreach (var familyMember in familyList)
        {
            if (!familyMember.IsGraspable()) continue;

            var killer = hulks.FindFirstAlive(hulk => contactTest.Touches(hulk, familyMember));
            if (killer is not null) yield return new HulkKilledFamilyMemberResult(killer, familyMember);
        }
    }
}
