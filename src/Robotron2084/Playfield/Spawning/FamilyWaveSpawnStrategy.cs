using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Models;
using Robotron2084.Playfield.Spawning.Models;

namespace Robotron2084.Playfield.Spawning;

/// <summary>Puts the wave's family on the field, off the electrodes: the Mikeys first, then the Mommies, then the Daddies.</summary>
/// <remarks>
///     Original source: <c>RRH11.ASM</c> <c>HUMSTV</c>, which places them at random. The order matters, because it decides
///     who
///     holds which place in the <see cref="FamilyList" />. A family member will not step onto an electrode, so one put on top of
///     an
///     electrode would be stuck for the whole wave; each is therefore placed with its own box clear of them (notes §77,
///     §88). Do not revert this without asking: notes §88.2 records it as a deliberate departure.
/// </remarks>
public sealed class FamilyWaveSpawnStrategy : IWaveSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveSpawnParams waveSpawnParams)
    {
        var waveParams = waveSpawnParams.PlayField.WaveParams;
        SpawnKind(waveSpawnParams, FamilyMemberKind.Mikey, waveParams.MikeyCount);
        SpawnKind(waveSpawnParams, FamilyMemberKind.Mommy, waveParams.MommyCount);
        SpawnKind(waveSpawnParams, FamilyMemberKind.Daddy, waveParams.DaddyCount);
    }

    /// <summary>Puts a number of one family member on the field.</summary>
    /// <param name="waveSpawnParams">The field being filled and what is needed to choose spots on it.</param>
    /// <param name="kind">Which member.</param>
    /// <param name="count">How many of them.</param>
    private static void SpawnKind(WaveSpawnParams waveSpawnParams, FamilyMemberKind kind, int count)
    {
        var playField = waveSpawnParams.PlayField;
        var playfieldEntities = waveSpawnParams.PlayfieldEntities;
        var placement = waveSpawnParams.SpawnPlacement;
        for (var i = 0; i < count; i++)
        {
            var position = placement.FindSpawnPoint(playField.PlayfieldEntities.Electrodes.IsClearOf, FamilyMember.GetSpawnSquarePortPixels(kind));
            playfieldEntities.FamilyList.Add(new FamilyMember(playField.EntityParams, position, kind));
        }
    }
}
