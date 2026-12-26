using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>Puts the wave's electrodes on the field: outside the <see cref="PlayerClearArea" /> and clear of everything put down before them.</summary>
/// <remarks>
///     Electrodes do not appear strip by strip, so they are not queued to materialise.
///     Disassembly: <c>INITIALISE_ALL_ELECTRODES</c> (<c>$3950</c>).
/// </remarks>
public sealed class WaveStartElectrodeSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        if (IndestructibleElectrodeTypes.Find(playField.WaveParams.ElectrodeType) is { } electrodeTypeRow)
        {
            SpawnIndestructible(waveStartSpawnParams, electrodeTypeRow);
            return;
        }

        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        var wave = playField.WaveParams.WaveNumber;
        var playerClearArea = PlayerClearArea.GetForWave(wave).ForElectrodes();
        for (var i = 0; i < playField.WaveParams.ElectrodeCount; i++)
        {
            var position = placement.FindPosition(Electrode.GetArcadeCollisionSize(wave), playerClearArea, playfieldEntities.IsClearAtWaveStart);
            playfieldEntities.Electrodes.Add(CreateElectrode(playField, position));
        }
    }

    /// <summary>Puts the wave's electrodes on when nothing can destroy them.</summary>
    /// <param name="waveStartSpawnParams">What the wave start gives every spawn strategy.</param>
    /// <param name="electrodeTypeRow">The type of electrode the wave has.</param>
    private static void SpawnIndestructible(WaveStartSpawnParams waveStartSpawnParams, IndestructibleElectrodeTypeRow electrodeTypeRow)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var playerClearArea = PlayerClearArea.GetForWave(playField.WaveParams.WaveNumber).ForElectrodes();
        for (var i = 0; i < playField.WaveParams.ElectrodeCount; i++)
        {
            var position = waveStartSpawnParams.SpawnPlacement.FindPosition(electrodeTypeRow.CollisionSize, playerClearArea,
                playfieldEntities.IsClearAtWaveStart);
            playfieldEntities.IndestructibleElectrodes.Add(new IndestructibleElectrode(playField.TextureSet, position, electrodeTypeRow));
        }
    }

    /// <summary>Makes one of the wave's electrodes: a Christmas tree if the wave has them, or else an ordinary one.</summary>
    /// <param name="playField">The playfield it is for.</param>
    /// <param name="position">Where its top-left corner goes.</param>
    private static Electrode CreateElectrode(PlayField playField, IntVector2 position)
    {
        var waveParams = playField.WaveParams;
        if (waveParams.EnableXmasTreeElectrodes)
            return new XmasTreeElectrode(playField.TextureSet, playField.GameEvents, position, waveParams.WaveNumber);

        return new Electrode(playField.TextureSet, playField.GameEvents, position, waveParams.WaveNumber);
    }
}
