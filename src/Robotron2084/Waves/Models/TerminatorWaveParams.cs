using Robotron2084.Tuning;

namespace Robotron2084.Waves.Models;

/// <summary>
///     Who is left to destroy in a Terminator wave as a life starts. They all come in through the walls, so none is on the
///     playfield yet. Port only (notes §175).
/// </summary>
/// <param name="Terminators">How many Terminators are left.</param>
/// <param name="HasHunterKiller">Whether the hunter killer is left.</param>
public sealed record TerminatorWaveParams(int Terminators, bool HasHunterKiller)
{
    /// <summary>A Terminator wave nobody has played yet.</summary>
    public static readonly TerminatorWaveParams Full = new(TerminatorTuning.GroupSizes.Sum(), true);
}
