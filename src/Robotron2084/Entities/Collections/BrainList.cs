using Robotron2084.Entities.Extensions;

namespace Robotron2084.Entities.Collections;

/// <summary>The brains on the field.</summary>
public sealed class BrainList : EntityList<Brain>
{
    /// <summary>Lists each brain that can catch a family member just now, with the one it can catch.</summary>
    public IReadOnlyList<(Brain Brain, FamilyMember FamilyMember)> GetCatches()
    {
        List<(Brain, FamilyMember)> catches = [];
        foreach (var brain in this)
            if (brain.GetCatchableTarget() is { } familyMember)
                catches.Add((brain, familyMember));

        return catches;
    }

    /// <summary>Lists the brains that died while holding a family member, and so must let them go.</summary>
    public BrainList GetDeadBrainsHoldingVictim()
    {
        return [.. this.Where(brain => !brain.IsAlive() && brain.IsReprogramming())];
    }

    /// <summary>Makes every brain pick its target again, from the family as it is now.</summary>
    /// <param name="familyList">The family the brains pick from.</param>
    internal void RetargetAll(FamilyList familyList)
    {
        foreach (var brain in this) brain.Retarget(familyList.GetNearestSlot(brain.Position));
    }
}
