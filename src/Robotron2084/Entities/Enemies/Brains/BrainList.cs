using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;

namespace Robotron2084.Entities.Enemies.Brains;

/// <summary>The brains on the field.</summary>
public sealed class BrainList : EntityList<Brain>
{
    /// <summary>Lists the brains that died while holding a family member, and so must let them go.</summary>
    public BrainList GetDeadBrainsHoldingVictim()
    {
        return [.. this.Where(brain => !brain.IsAlive() && brain.IsReprogramming())];
    }

    /// <summary>Finds the brain holding a family member or player, or null when none is.</summary>
    /// <param name="victim">The family member or player.</param>
    internal Brain? FindHolding(IBrainVictim victim)
    {
        for (var index = 0; index < Count; index++)
        {
            var brain = this[index];
            if (brain.GetVictim() == victim)
                return brain;
        }

        return null;
    }

    /// <summary>
    ///     Finds each brain that was shot while it was reprogramming a family member. The family member is lost, no prog
    ///     appears, and a skull is left where they stood.
    /// </summary>
    /// <returns>One result for each such brain, found one at a time.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNKIL</c>, which checks whether the brain was past <c>BMUT3</c>
    ///             and, if so, frees the family member and drops a skull
    ///         </item>
    ///         <item>Disassembly: <c>BRAIN_COLLISION_HANDLER</c> (<c>$1DD6</c>)</item>
    ///     </list>
    /// </remarks>
    internal IEnumerable<BrainLostVictimResult> GetVictimsLost()
    {
        foreach (var brain in GetDeadBrainsHoldingVictim())
            yield return new BrainLostVictimResult(brain);
    }

    /// <summary>
    ///     Finds each brain catching the family member it is chasing, brain by brain. The brain stops and the family member
    ///     starts being turned into a prog.
    /// </summary>
    /// <param name="robotFreeze">Says whether the robots are held still. No brain catches anyone while they are.</param>
    /// <returns>
    ///     One result for each catch, found one at a time. Each is responded to before the next is looked for, so a family
    ///     member two brains reach is caught once, by the first brain in the list.
    /// </returns>
    /// <remarks>The test for being close enough is the brain's own (<see cref="Brain.GetCatchableTarget" />).</remarks>
    internal IEnumerable<BrainCaughtFamilyMemberResult> GetCatches(IRobotFreeze robotFreeze)
    {
        if (robotFreeze.RobotsFrozen())
            yield break;

        foreach (var brain in this)
            if (brain.GetCatchableTarget() is { } familyMember)
                yield return new BrainCaughtFamilyMemberResult(brain, familyMember);
    }

    /// <summary>Makes every brain pick its target again, from the family as it is now.</summary>
    /// <param name="familyList">The family the brains pick from.</param>
    internal void RetargetAll(FamilyList familyList)
    {
        foreach (var brain in this)
            brain.Retarget(familyList.GetNearestSlot(brain.Position));
    }
}
