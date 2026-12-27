using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Gives a CLASSIC game its waves, which are the arcade's.</summary>
/// <param name="classicWaves">The waves.</param>
public sealed class ClassicWaveSource(ClassicWaves classicWaves) : IWaveSource
{
    /// <inheritdoc />
    public WaveParams GetWaveParams(int waveNumber)
    {
        return WaveParams.CreateFromWave(waveNumber, classicWaves.GetParameters(waveNumber));
    }
}
