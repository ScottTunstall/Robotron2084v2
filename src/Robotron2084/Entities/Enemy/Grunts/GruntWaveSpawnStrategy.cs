using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemy.Grunts;

/// <summary>
///     Puts the wave's grunts on the field: off the electrodes and not too near where the player starts. Grunts may
///     stand on each other.
/// </summary>
/// <remarks>Each grunt gets the wave's stagger limit, which shrinks as grunts die (notes §29).</remarks>
public sealed class GruntWaveSpawnStrategy : IWaveSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveSpawnParams waveSpawnParams)
    {
        var playField = waveSpawnParams.PlayField;
        var playfieldEntities = waveSpawnParams.PlayfieldEntities;
        var placement = waveSpawnParams.SpawnPlacement;
        for (var i = 0; i < playField.WaveParams.GruntCount; i++)
        {
            var position = placement.FindSpawnPointAwayFrom(
                waveSpawnParams.PlayerStart, SpawnTuning.GruntMinDistanceFromPlayer, playField.PlayfieldEntities.Electrodes.IsClearOf);
            var grunt = new Grunt(playField.EntityParams, position, playField.WaveParams.GruntMoveDelay);
            playfieldEntities.Grunts.Add(grunt);
        }
    }
}
