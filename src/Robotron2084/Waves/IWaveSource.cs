using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Where a game's waves come from. It is all that the game knows about a wave table, so each game style can keep its waves in its own way.</summary>
public interface IWaveSource
{
    /// <summary>Gets what a wave starts with.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    WaveParams GetWaveParams(int waveNumber);
}
