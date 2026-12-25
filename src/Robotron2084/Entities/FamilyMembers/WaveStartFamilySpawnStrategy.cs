using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;

namespace Robotron2084.Entities.FamilyMembers;

/// <summary>Puts the wave's family anywhere on the field: the Mikeys first, then the Mommies, then the Daddies.</summary>
/// <remarks>
///     Original source: <c>RRH11.ASM</c> <c>HUMSTV</c>, which places them at random. The order matters, because it decides
///     who
///     holds which place in the <see cref="FamilyList" />. A family member will not step onto an electrode, so one put on top of
///     an electrode would be stuck for the whole wave. The electrodes are put down after the family and keep clear of them, so
///     none starts on one (notes §88.2).
/// </remarks>
public sealed class WaveStartFamilySpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var waveParams = waveStartSpawnParams.PlayField.WaveParams;
        SpawnKind(waveStartSpawnParams, FamilyMemberKind.Mikey, waveParams.MikeyCount);
        SpawnKind(waveStartSpawnParams, FamilyMemberKind.Mommy, waveParams.MommyCount);
        SpawnKind(waveStartSpawnParams, FamilyMemberKind.Daddy, waveParams.DaddyCount);
    }

    /// <summary>Puts a number of one family member on the field.</summary>
    /// <param name="waveStartSpawnParams">The field being filled and what is needed to choose spots on it.</param>
    /// <param name="kind">Which member.</param>
    /// <param name="count">How many of them.</param>
    private static void SpawnKind(WaveStartSpawnParams waveStartSpawnParams, FamilyMemberKind kind, int count)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        for (var i = 0; i < count; i++)
        {
            var position = placement.PickRandomPosition(kind.GetArcadeCollisionSize());
            playfieldEntities.FamilyList.Add(new FamilyMember(playField.EntityParams, position, kind));
        }
    }
}
