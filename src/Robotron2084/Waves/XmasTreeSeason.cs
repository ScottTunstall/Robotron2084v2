using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Keeps the Christmas tree electrodes for December (port only, notes §168).</summary>
/// <remarks>The wave tables say which waves have the trees. This puts them away for the rest of the year.</remarks>
public static class XmasTreeSeason
{
    /// <summary>The month the trees are out in: December.</summary>
    private const int December = 12;

    /// <summary>Gives a wave its ordinary electrodes back in every month but December. A wave with no trees is left as it is.</summary>
    /// <param name="waveParams">The wave as its table gives it.</param>
    /// <param name="timeProvider">Says what month it is, where the player is.</param>
    public static WaveParams Apply(WaveParams waveParams, TimeProvider timeProvider)
    {
        if (!waveParams.EnableXmasTreeElectrodes || timeProvider.GetLocalNow().Month == December)
            return waveParams;

        return waveParams with { EnableXmasTreeElectrodes = false };
    }
}
