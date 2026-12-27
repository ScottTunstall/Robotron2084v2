using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Players;
using Robotron2084.Waves;

namespace Robotron2084.Entities.FamilyMembers;

/// <summary>
///     The family on the field: Mommy, Daddy and Mikey, each in a numbered place that the brains and hulks pick them
///     by.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRH11.ASM</c> <c>HTAB</c>, the family list that
///             <c>HUMSTV</c> fills, and <c>RRB10.ASM</c> <c>GETHTG</c>, which searches it
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c>, the list at <c>$B354</c> and
///             <c>FIND_NEAREST_FAMILY_MEMBER_TO_PROG</c> (<c>$1B95</c>)
///         </item>
///     </list>
///     A member who is dead or in
///     a brain's hold is off the ROM's list, so their place reads as empty.
/// </remarks>
public sealed class FamilyList : EntityList<FamilyMember>
{
    /// <summary>The first place in the family list.</summary>
    /// <remarks>Disassembly: <c>$B354</c>.</remarks>
    internal const int FirstSlot = 0;

    /// <summary>
    ///     The last place in the family list. It is empty unless the wave has <see cref="SlotCount" /> family members, so
    ///     a hulk that is given it hunts the player.
    /// </summary>
    /// <remarks>Disassembly: <c>$B3A2</c>, which <c>HULK_INITIALISE</c> gives to about one hulk in four (<c>$01B9</c>).</remarks>
    internal const int LastSlot = SlotCount - 1;

    /// <summary>How many places the family list has.</summary>
    /// <remarks>Disassembly: the list runs from <c>$B354</c> up to, but not including, <c>$B3A4</c>, at two bytes a place.</remarks>
    internal const int SlotCount = WaveLimits.MostFamilyMembers;

    /// <summary>The next place to give out. The places are given out in order, starting from the first.</summary>
    private int _nextSlot;

    /// <summary>Puts a member in the next free place.</summary>
    /// <param name="entity">The member to add.</param>
    /// <exception cref="ArgumentNullException">The member is null.</exception>
    /// <exception cref="InvalidOperationException">Every one of the <see cref="SlotCount" /> places is taken.</exception>
    /// <remarks>Original source: <c>RRH11.ASM</c> <c>HUMSTV</c>.</remarks>
    public override void Add(FamilyMember entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (_nextSlot >= SlotCount)
            throw new InvalidOperationException($"The family list has only {SlotCount} places.");

        entity.FamilySlot = _nextSlot++;
        base.Add(entity);
    }

    /// <summary>Says whether any member is still standing on the field and free.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNL0</c>, <c>MOMCNT + DADCNT + KIDCNT</c> not being zero.</remarks>
    internal bool AnyAvailable()
    {
        return this.Any(familyMember => familyMember.IsGraspable());
    }

    /// <summary>Counts the members of one kind who are standing on the field and free.</summary>
    /// <param name="kind">Which family member to count.</param>
    /// <returns>How many there are. One in a brain's hold is not counted.</returns>
    internal int CountGraspable(FamilyMemberKind kind)
    {
        var count = 0;
        for (var index = 0; index < Count; index++)
        {
            var familyMember = this[index];
            if (familyMember.Kind == kind && familyMember.IsGraspable())
                count++;
        }

        return count;
    }

    /// <summary>Finds the member in a place, if they are still standing and free.</summary>
    /// <param name="slot">The place to look in.</param>
    /// <returns>The member, or null when the place reads as empty. That is how a brain loses its target and looks for another.</returns>
    internal FamilyMember? GetMemberInSlot(int slot)
    {
        for (var index = 0; index < Count; index++)
        {
            var familyMember = this[index];
            if (familyMember.FamilySlot == slot && familyMember.IsGraspable())
                return familyMember;
        }

        return null;
    }

    /// <summary>Finds the place of the member nearest a point. When two are as near as each other, the later place wins.</summary>
    /// <param name="from">The point to measure from, such as a brain's top-left corner.</param>
    /// <returns>The place, or <see cref="FirstSlot" /> when every place is empty.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>GETHTG</c></item>
    ///         <item>Disassembly: <c>FIND_NEAREST_FAMILY_MEMBER_TO_PROG</c> (<c>$1B95</c>)</item>
    ///     </list>
    ///     This is
    ///     where the arcade's "all the brains chase Mikey" bug lives. A brain picks its target as it is
    ///     made, before the family exists, so every brain leaves with the first place in hand; Mikey
    ///     fills that place, because the Mikeys are made first. Each brain keeps the place until it
    ///     empties (notes §18.8).
    /// </remarks>
    internal int GetNearestSlot(IntVector2 from)
    {
        var nearestSlot = FirstSlot;
        var nearestDistance = int.MaxValue;
        foreach (var familyMember in this)
        {
            if (!familyMember.IsGraspable())
                continue;

            var distance = ScreenSize.ToColumnAndRowDistance(familyMember.Position, from);
            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearestSlot = familyMember.FamilySlot;
            }
        }

        return nearestSlot;
    }

    /// <summary>Lists the places that still hold a member who is standing on the field and free, lowest place first.</summary>
    /// <returns>
    ///     The places. When a wave or a life ends, these are the places the arcade's list is left holding, and the next
    ///     wave's hulks pick what to stalk from them.
    /// </returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HTAB</c>, which is only cleared when the next family is put on.</item>
    ///         <item>
    ///             Disassembly: <c>CLEAR_FAMILY_MEMBER_LIST</c> (<c>$0200</c>), called only from
    ///             <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>), which runs after the hulks are made (<c>$2831</c>, then
    ///             <c>$283A</c>).
    ///         </item>
    ///     </list>
    /// </remarks>
    internal IReadOnlyList<int> GetOccupiedSlots()
    {
        return [
            .. this.Where(familyMember => familyMember.IsGraspable())
            .Select(familyMember => familyMember.FamilySlot)
            .Order()
        ];
    }

    /// <summary>Finds the family members the players are rescuing, member by member in list order.</summary>
    /// <param name="players">The players.</param>
    /// <returns>
    ///     One result for each rescue, found one at a time. Each is responded to before the next is looked for, so a
    ///     rescued member is not rescued again.
    /// </returns>
    internal IEnumerable<PlayerRescuedFamilyMemberResult> GetRescues(PlayerList players)
    {
        foreach (var familyMember in this)
            if (familyMember.GetRescue(players) is { } rescue)
                yield return rescue;
    }
}
