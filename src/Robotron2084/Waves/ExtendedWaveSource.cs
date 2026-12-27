using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Gives an EXTENDED game its waves (port only).</summary>
/// <param name="extendedWaves">The waves.</param>
public sealed class ExtendedWaveSource(ExtendedWaves extendedWaves) : IWaveSource
{
    /// <inheritdoc />
    public WaveParams GetWaveParams(int waveNumber)
    {
        return WaveParams.CreateFromWave(waveNumber, extendedWaves.GetParameters(waveNumber));
    }
}
