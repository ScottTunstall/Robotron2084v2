using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>Puts the wave's electrodes on the field: clear of each other and not too near where the player starts.</summary>
/// <remarks>Electrodes do not appear strip by strip, so they are not queued to materialise.</remarks>
public sealed class WaveStartElectrodeSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        var wave = playField.WaveParams.WaveNumber;

        // A spot is found for a square the size of most things. The "2084" electrode is wider than that, so it is moved left if it would stick into the right wall, and the clearance is tested on the box it ends up with.
        var (electrodeWidth, electrodeHeight) = Electrode.GetCollisionSize(wave);
        var furthestRight = playField.GetPlayfieldBounds().Right - electrodeWidth;
        for (var i = 0; i < playField.WaveParams.ElectrodeCount; i++)
        {
            var position = placement.FindSpawnPointAwayFrom(
                waveStartSpawnParams.PlayerStart, SpawnTuning.ElectrodeMinDistanceFromPlayer,
                candidateBounds => playField.PlayfieldEntities.Electrodes.IsClearOf(
                    new Rectangle(Math.Min(candidateBounds.X, furthestRight), candidateBounds.Y, electrodeWidth, electrodeHeight)));
            position = position with { X = Math.Min(position.X, furthestRight) };
            playfieldEntities.Electrodes.Add(CreateElectrode(playField, position));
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
