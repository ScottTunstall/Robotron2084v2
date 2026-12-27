using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;

namespace Robotron2084.Entities.Enemies.Spheroids;

/// <summary>Puts the wave's spheroids on the field, each beside the left wall or the right wall.</summary>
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
            var position = Spheroid.GetStartPosition(playField.GetPlayfieldBounds(), placement, waveStartSpawnParams.Random);
            var spheroid = new Spheroid(playField.EntityParams, position, playField.WaveParams.MaxEnforcersPerSpheroidX2,
                playField.WaveParams.SpheroidDropDelay);
            playfieldEntities.Spheroids.Add(spheroid);
        }
    }
}
