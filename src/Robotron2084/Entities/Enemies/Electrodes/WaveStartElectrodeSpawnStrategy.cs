using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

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
        if (IndestructibleElectrodeTypes.Find(playField.WaveParams.IndestructibleElectrodeType) is { } electrodeTypeRow)
        {
            SpawnIndestructible(waveStartSpawnParams, electrodeTypeRow);
            return;
        }

        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        var playerClearArea = PlayerClearArea.GetForWave(playField.WaveParams.WaveNumber).ForElectrodes();
        var collisionSize = GetCollisionSize(playField.WaveParams);
        for (var i = 0; i < playField.WaveParams.ElectrodeCount; i++)
        {
            var position = placement.FindPosition(collisionSize, playerClearArea, playfieldEntities.IsClearAtWaveStart);
            playfieldEntities.Electrodes.Add(CreateElectrode(playField, position, waveStartSpawnParams.Random));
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

    /// <summary>Gets how big the wave's electrodes are, in arcade pixels.</summary>
    /// <param name="waveParams">The wave.</param>
    private static (int Width, int Height) GetCollisionSize(WaveParams waveParams)
    {
        if (waveParams.EnableXmasTreeElectrodes)
            return CollisionSizes.XmasElectrodeCollisionSize;

        return Electrode.GetArcadeCollisionSize(GetVariant(waveParams));
    }

    /// <summary>
    ///     Makes one of the wave's electrodes: a Christmas tree if the wave has them, or a present at random if it has those as
    ///     well, or else an ordinary one.
    /// </summary>
    /// <param name="playField">The playfield it is for.</param>
    /// <param name="position">Where its top-left corner goes.</param>
    /// <param name="random">Picks between a tree and a present. It is not used on a wave without presents.</param>
    private static Electrode CreateElectrode(PlayField playField, IntVector2 position, Random random)
    {
        var waveParams = playField.WaveParams;
        if (waveParams.EnableXmasTreeElectrodes && waveParams.EnableXmasPresentElectrodes && IsHeads(random))
            return new XmasPresentElectrode(playField.TextureSet, playField.GameEvents, position, waveParams.WaveNumber);

        if (waveParams.EnableXmasTreeElectrodes)
            return new XmasTreeElectrode(playField.TextureSet, playField.GameEvents, position, waveParams.WaveNumber);

        return new Electrode(playField.TextureSet, playField.GameEvents, position, waveParams.WaveNumber, GetVariant(waveParams));
    }

    /// <summary>Gets which of the arcade's shapes the wave's electrodes are, from 0.</summary>
    /// <param name="waveParams">The wave. Its electrodes are not ones that nothing can destroy.</param>
    private static int GetVariant(WaveParams waveParams)
    {
        return waveParams.ElectrodeVariant ?? WavePaletteTables.GetElectrodeVariant(waveParams.WaveNumber);
    }

    /// <summary>Tosses a coin.</summary>
    /// <param name="random">The field's random source.</param>
    private static bool IsHeads(Random random)
    {
        return random.Next(2) == 0;
    }
}
