using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.BerzerkRobots;

/// <summary>
///     Port only. Puts the wave's BerzerkRobots on the field, off the electrodes and not too near where the player starts, as
///     the grunts are.
/// </summary>
/// <remarks>
///     A new robot of the author's own with no wave table row yet (notes §138).
/// </remarks>
public sealed class WaveStartBerzerkRobotSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        for (var i = 0; i < playField.WaveParams.BerzerkRobotCount; i++)
        {
            var position = waveStartSpawnParams.SpawnPlacement.FindSpawnPointAwayFrom(
                waveStartSpawnParams.PlayerStart, SpawnTuning.GruntMinDistanceFromPlayer, playField.PlayfieldEntities.Electrodes.IsClearOf);
            var berzerkRobot = new BerzerkRobot(playField.EntityParams, position);
            waveStartSpawnParams.PlayfieldEntities.BerzerkRobots.Add(berzerkRobot);
        }
    }
}
