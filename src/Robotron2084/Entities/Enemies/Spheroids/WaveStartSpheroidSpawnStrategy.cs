using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Spheroids;

/// <summary>Puts the wave's spheroids on the field, well away from where the player starts and most often near a wall.</summary>
/// <remarks>
///     Each spheroid picks at random how many enforcers it will drop from the wave's <c>ENFNUM</c>, and drops them at the
///     wave's <c>CDPTIM</c> pace (notes §11.2).
/// </remarks>
public sealed class WaveStartSpheroidSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        for (var i = 0; i < playField.WaveParams.SpheroidCount; i++)
        {
            var position =
                placement.FindSpheroidSpawnPointAwayFrom(waveStartSpawnParams.PlayerStart, SpheroidTuning.MinDistanceFromPlayer);
            var spheroid = new Spheroid(playField.EntityParams, position, playField.WaveParams.MaxDropsX2,
                playField.WaveParams.SpheroidDropDelay);
            playfieldEntities.Spheroids.Add(spheroid);
        }
    }
}
