using System.Collections.Frozen;
using Robotron2084.Core;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Session.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Gives the first waves their Christmas electrodes in December (port only, notes §168).</summary>
/// <remarks>
///     The wave tables know nothing about them, so a change to a table cannot bring them out or put them away. The arcade has
///     none. The author has decided that CLASSIC has the trees on wave 1: do not revert without asking.
/// </remarks>
public static class XmasElectrodeSeason
{
    /// <summary>Which waves have them, for each game style.</summary>
    private static readonly FrozenDictionary<GameStyle, XmasElectrodeWaves> Waves = new Dictionary<GameStyle, XmasElectrodeWaves>
    {
        [GameStyle.Classic] = new(LastTreeWave: 1, LastPresentWave: 0),
        [GameStyle.Extended] = new(LastTreeWave: 7, LastPresentWave: 7)
    }.ToFrozenDictionary();

    /// <summary>Turns a wave's electrodes into Christmas ones, when it is December and the wave is one that has them.</summary>
    /// <param name="waveParams">The wave as its table gives it.</param>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="timeProvider">Says what month it is, where the player is.</param>
    /// <remarks>Only the arcade's own electrode is changed. A wave with another type, such as a bonus room, keeps it.</remarks>
    public static WaveParams Apply(WaveParams waveParams, GameStyle gameStyle, TimeProvider timeProvider)
    {
        if (!XmasSeason.IsNow(timeProvider) || waveParams.ElectrodeType != ElectrodeType.Ordinary)
            return waveParams;

        var xmasElectrodeWaves = Waves[gameStyle];
        return waveParams with
        {
            EnableXmasTreeElectrodes = waveParams.WaveNumber <= xmasElectrodeWaves.LastTreeWave,
            EnableXmasPresentElectrodes = waveParams.WaveNumber <= xmasElectrodeWaves.LastPresentWave
        };
    }
}
