using Robotron2084.Core.Models;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Hulks;

/// <summary>
///     Puts the wave's hulks on the field, outside the <see cref="PlayerClearArea" />, and gives each one something to head
///     for.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRH11.ASM</c> <c>HULKST</c>; the beat interval is the wave's <c>HLKSPD</c></item>
///         <item>Disassembly: <c>HULK_INITIALISE</c> (<c>$017C</c>) and <c>GET_FAMILY_MEMBER_FROM_LIST</c> (<c>$0237</c>)</item>
///     </list>
///     About one hulk in four is given the last place in the family list. That place is empty, so the hulk hunts the
///     player
///     for the whole wave.
///     The other three in four search the family list. But the hulks are made before this wave's family, so the list they
///     search is the one left over from the last wave or life: the places of the family members who were still on the
///     field
///     when it ended. Each hulk that searches takes the next of those places in turn. It then stalks whoever is put in
///     that
///     place this time, and hunts the player once that family member has been rescued or killed. It never picks anyone
///     else.
///     When nobody was left on the field last time, the search finds nothing. The arcade then follows a pointer that leads
///     nowhere, and the hulk heads for a spot off the top-right corner (<see cref="Hulk.GetPhantomTargetPosition" />).
///     This is
///     why many hulks wander off instead of hunting (notes §144).
/// </remarks>
public sealed class WaveStartHulkSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <summary>
    ///     A hulk whose random number is this or less searches the family list. That is about three hulks in four. The
    ///     rest are given <see cref="FamilyList.LastSlot" />.
    /// </summary>
    /// <remarks>Disassembly: <c>$01B5</c>, <c>CMPA #$C0 / BLS</c>.</remarks>
    private const int SearchFamilyListThreshold = 0xC0;

    /// <summary>
    ///     Each hulk picks a random number from 0 up to one less than this, to decide what it heads for (see
    ///     <see cref="SearchFamilyListThreshold" />).
    /// </summary>
    /// <remarks>Disassembly: <c>$01B3</c>, <c>LDA $84</c>, one random byte.</remarks>
    private const int TargetMaxExclusive = 256;

    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        var phantomTargetPosition = Hulk.GetPhantomTargetPosition(playField.GetPlayfieldBounds());
        var playerClearArea = PlayerClearArea.GetForWave(playField.WaveParams.WaveNumber).IncludingRightEdge();
        var nextSlotToSearch = FamilyList.FirstSlot;
        for (var i = 0; i < playField.WaveParams.HulkCount; i++)
        {
            var position = waveStartSpawnParams.SpawnPlacement.FindPosition(CollisionSizes.HulkCollisionSize, playerClearArea);
            int? slot = FamilyList.LastSlot;
            var isSearchingFamilyList = waveStartSpawnParams.Random.Next(TargetMaxExclusive) <= SearchFamilyListThreshold;
            if (isSearchingFamilyList)
                (slot, nextSlotToSearch) = FindNextLeftOverSlot(waveStartSpawnParams.FamilySlotsLeftOver, nextSlotToSearch);

            // With its family member gone, the hulk goes for the nearer player, which needs the hulk's own position.
            Hulk? hulk = null;
            Func<IntVector2> getTargetPosition = () => phantomTargetPosition;
            if (slot is { } stalkedSlot)
                getTargetPosition = () => playField.PlayfieldEntities.FamilyList.GetMemberInSlot(stalkedSlot)?.Position ??
                                          playField.PlayfieldPlayers.GetNearestPlayerPosition(hulk!.Position);

            hulk = new Hulk(playField.EntityParams, position, playField.WaveParams.HulkBeatIntervalArcadeFrames, getTargetPosition);
            waveStartSpawnParams.PlayfieldEntities.Hulks.Add(hulk);
        }
    }

    /// <summary>
    ///     Finds the next place in the left-over family list that held a family member, going round the list from where
    ///     the last search stopped.
    /// </summary>
    /// <param name="familySlotsLeftOver">The places that still held a family member when the last wave or life ended.</param>
    /// <param name="nextSlotToSearch">The place to start looking from.</param>
    /// <returns>
    ///     <c>Slot</c> is the place found, or null when no place held anyone. <c>NextSlotToSearch</c> is the place
    ///     to start looking from next time: the place after the one found, or the same place when none was found.
    /// </returns>
    /// <remarks>Disassembly: <c>GET_FAMILY_MEMBER_FROM_LIST</c> (<c>$0237</c>), whose cursor is kept at <c>$9849</c>.</remarks>
    private static (int? Slot, int NextSlotToSearch) FindNextLeftOverSlot(IReadOnlyList<int> familySlotsLeftOver, int nextSlotToSearch)
    {
        for (var searched = 0; searched < FamilyList.SlotCount; searched++)
        {
            var slot = (nextSlotToSearch + searched) % FamilyList.SlotCount;
            if (familySlotsLeftOver.Contains(slot))
                return (slot, slot + 1);
        }

        return (null, nextSlotToSearch);
    }
}
