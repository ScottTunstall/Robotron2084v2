using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Models;

/// <summary>What a playfield needs to start a wave: the wave's numbers, which of the arcade's bugs it keeps, and what the last wave left.</summary>
public sealed record WaveStartParams
{
    /// <summary>Makes the parameters for the start of a wave.</summary>
    /// <param name="waveParams">The wave's numbers: how many of each kind, and how fast.</param>
    /// <param name="arcadeBugs">Which of the arcade's bugs the wave keeps.</param>
    /// <param name="familySlotsLeftOver">
    ///     The places in the family list that still held a family member when the last wave or life ended. The hulks pick what
    ///     to stalk from these. Null means none were left.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="waveParams" /> or <paramref name="arcadeBugs" /> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A place in the family list is below 0.</exception>
    public WaveStartParams(WaveParams waveParams, ArcadeBugParams arcadeBugs, IReadOnlyList<int>? familySlotsLeftOver = null)
    {
        ArgumentNullException.ThrowIfNull(waveParams);
        ArgumentNullException.ThrowIfNull(arcadeBugs);
        foreach (var slot in familySlotsLeftOver ?? [])
            ArgumentOutOfRangeException.ThrowIfNegative(slot);

        WaveParams = waveParams;
        ArcadeBugs = arcadeBugs;
        FamilySlotsLeftOver = familySlotsLeftOver;
    }

    /// <summary>The wave's numbers: how many of each kind, and how fast.</summary>
    public WaveParams WaveParams { get; }

    /// <summary>Which of the arcade's bugs the wave keeps.</summary>
    public ArcadeBugParams ArcadeBugs { get; }

    /// <summary>The places in the family list that still held a family member, or null for none.</summary>
    public IReadOnlyList<int>? FamilySlotsLeftOver { get; }
}
