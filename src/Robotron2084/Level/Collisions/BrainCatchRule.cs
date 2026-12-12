using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>A brain catching the family member it is chasing. The brain stops and the family member starts being turned into a prog.</summary>
/// <remarks>
///     The test for being close enough is the brain's own (<see cref="Brain.GetCatchableTarget" />). No brain
///     catches anyone while the robots are held still.
/// </remarks>
/// <param name="robotFreeze">Says whether the robots are held still.</param>
/// <param name="brains">The brains.</param>
internal sealed class BrainCatchRule(IRobotFreeze robotFreeze, BrainList brains) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        if (robotFreeze.RobotsFrozen()) yield break;

        foreach (var (brain, familyMember) in brains.GetCatches())
            yield return new BrainCaughtFamilyMemberResult(brain, familyMember);
    }
}
