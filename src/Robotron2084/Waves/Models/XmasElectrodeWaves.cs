namespace Robotron2084.Waves.Models;

/// <summary>Which waves of a game have Christmas electrodes in December (port only, notes §168).</summary>
/// <param name="LastTreeWave">The last wave with Christmas trees. Every wave from 1 to this one has them.</param>
/// <param name="LastPresentWave">The last wave where some of the trees are presents, or 0 when none has any.</param>
public sealed record XmasElectrodeWaves(int LastTreeWave, int LastPresentWave);
