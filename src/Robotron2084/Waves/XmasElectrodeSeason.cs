using Robotron2084.Core;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Keeps the Christmas electrodes for December (port only, notes §168).</summary>
/// <remarks>The wave tables say which waves have the trees and the presents. This puts them away for the rest of the year.</remarks>
public static class XmasElectrodeSeason
{
    /// <summary>Gives a wave its ordinary electrodes back in every month but December. A wave with no Christmas electrodes is left as it is.</summary>
    /// <param name="waveParams">The wave as its table gives it.</param>
    /// <param name="timeProvider">Says what month it is, where the player is.</param>
    public static WaveParams Apply(WaveParams waveParams, TimeProvider timeProvider)
    {
        if (XmasSeason.IsNow(timeProvider))
            return waveParams;

        return waveParams with { EnableXmasTreeElectrodes = false, EnableXmasPresentElectrodes = false };
    }
}
