using Robotron2084.Playfield.Spawning.Models;

namespace Robotron2084.Playfield.Spawning;

/// <summary>Puts one kind of thing on the field for a wave.</summary>
public interface IWaveStartSpawnStrategy
{
    /// <summary>Puts this wave's share of the kind on the field.</summary>
    /// <param name="waveStartSpawnParams">The field being filled and what is needed to choose spots on it.</param>
    void Spawn(WaveStartSpawnParams waveStartSpawnParams);
}
