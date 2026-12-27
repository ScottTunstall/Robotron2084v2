using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;

namespace Robotron2084.Entities.Enemies.Quarks;

/// <summary>Puts the wave's quarks on the field, each somewhere along the top wall or the bottom wall.</summary>
/// <remarks>
///     Each quark picks at random how many tanks it will drop from the wave's <c>ENFNUM</c>, and drops them at the wave's
///     <c>TDPTIM</c> pace. Where it starts is the quark's own rule (<see cref="Quark.GetStartPosition" />).
/// </remarks>
public sealed class WaveStartQuarkSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        for (var i = 0; i < playField.WaveParams.QuarkCount; i++)
        {
            var position = Quark.GetStartPosition(playField.GetPlayfieldBounds(), waveStartSpawnParams.SpawnPlacement, waveStartSpawnParams.Random);
            var quark = new Quark(playField.EntityParams, position,
                new QuarkWaveParams(playField.WaveParams.MaxTanksPerQuarkX2, playField.WaveParams.QuarkDropDelay, playField.WaveParams.QuarkMaxSpeed));
            playfieldEntities.Quarks.Add(quark);
        }
    }
}
