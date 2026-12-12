using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A brain shot while it was reprogramming a family member. The family member is lost, no prog appears, and a skull is left where
///     they stood.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRB10.ASM</c> <c>BRNKIL</c>, which checks whether the brain was past <c>BMUT3</c>
///             and, if so, frees the family member and drops a skull
///         </item>
///         <item>Disassembly: <c>BRAIN_COLLISION_HANDLER</c> (<c>$1DD6</c>)</item>
///     </list>
/// </remarks>
/// <param name="brains">The brains.</param>
internal sealed class BrainVictimReleaseRule(BrainList brains) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var brain in brains.GetDeadBrainsHoldingVictim())
            yield return new BrainLostVictimResult(brain);
    }
}
