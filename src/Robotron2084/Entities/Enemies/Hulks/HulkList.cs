using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.FamilyMembers;

namespace Robotron2084.Entities.Enemies.Hulks;

/// <summary>The hulks on the field.</summary>
public sealed class HulkList : EntityList<Hulk>
{
    /// <summary>Finds the electrodes the hulks are walking onto, hulk by hulk.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>One result for each hulk that touches an electrode, found one at a time.</returns>
    internal IEnumerable<HulkHitElectrodeResult> GetElectrodeHits(ElectrodeList electrodes)
    {
        foreach (var hulk in this)
            if (hulk.GetElectrodeHit(electrodes) is { } hit)
                yield return hit;
    }

    /// <summary>Finds the family members the hulks have just trodden on, hulk by hulk in list order.</summary>
    /// <param name="familyList">The family.</param>
    /// <param name="robotFreeze">Says whether the robots are held still. No hulk stomps anyone while they are.</param>
    /// <returns>
    ///     One result for each family member stomped, found one at a time. Each is responded to before the next is looked
    ///     for, so a family member two hulks tread on is stomped once, by the first hulk in the list.
    /// </returns>
    internal IEnumerable<HulkKilledFamilyMemberResult> GetFamilyMembersStomped(FamilyList familyList, IRobotFreeze robotFreeze)
    {
        if (robotFreeze.RobotsFrozen())
            yield break;

        foreach (var hulk in this)
            if (hulk.GetFamilyMemberStomped(familyList) is { } stomped)
                yield return stomped;
    }
}
