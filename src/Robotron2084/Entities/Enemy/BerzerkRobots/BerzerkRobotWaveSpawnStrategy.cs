using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemy.BerzerkRobots;

/// <summary>
///     Port only. Puts the wave's BerzerkRobots on the field, off the electrodes and not too near where the player starts, as
///     the grunts are.
/// </summary>
/// <remarks>
///     A new robot of the author's own with no wave table row yet (notes §138).
/// </remarks>
public sealed class BerzerkRobotWaveSpawnStrategy : IWaveSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveSpawnParams waveSpawnParams)
    {
        var playField = waveSpawnParams.PlayField;
        for (var i = 0; i < playField.WaveParams.BerzerkRobotCount; i++)
        {
            var position = waveSpawnParams.SpawnPlacement.FindSpawnPointAwayFrom(
                waveSpawnParams.PlayerStart, SpawnTuning.GruntMinDistanceFromPlayer, playField.PlayfieldEntities.Electrodes.IsClearOf);
            var berzerkRobot = new BerzerkRobot(playField.EntityParams, position);
            waveSpawnParams.PlayfieldEntities.BerzerkRobots.Add(berzerkRobot);
        }
    }
}
