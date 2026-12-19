using Robotron2084.Entities.Collections;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>How many more shells the tanks may fire this wave.</summary>
internal sealed class TankShellLimit
{
    private readonly TankShellList _tankShells;

    /// <summary>True when a fizzled shell stays on the wave's shell count, as in the arcade.</summary>
    private readonly bool _tankShellBugEnabled;

    /// <summary>
    ///     How many shells the tanks have fired this wave, less the ones the player has shot. A shell that fizzles out is
    ///     never taken off, so the tanks stop firing once the limit is reached (notes §53).
    /// </summary>
    private int _shellsFiredThisWave;

    /// <summary>Makes the limit for one wave, with no shells fired.</summary>
    /// <param name="tankShells">The shells on the playfield.</param>
    /// <param name="tankShellBugEnabled">True when a fizzled shell stays on the wave's shell count, as in the arcade.</param>
    public TankShellLimit(TankShellList tankShells, bool tankShellBugEnabled)
    {
        _tankShells = tankShells;
        _tankShellBugEnabled = tankShellBugEnabled;
    }

    /// <summary>
    ///     Says whether a tank may fire another shell: there must be room for it on the screen, and the wave's count of
    ///     shells must not be used up.
    /// </summary>
    /// <remarks>
    ///     The limit on the screen (<see cref="TankShellTuning.MaxActiveShells" />) is not the arcade's: do not revert without
    ///     asking (notes §163).
    ///     The wave's count is the arcade's. Original source: <c>RRTK4.ASM</c> <c>TNKFIR</c>, <c>SHLCNT</c>. The ROM stops
    ///     only when the count is higher than the limit (<c>LBHI</c>), so a count equal to it still fires.
    ///     With the tank shell bug switched off, only the shells on the screen count, so the limit on the screen is the only
    ///     one.
    /// </remarks>
    public bool CanFireShell()
    {
        if (_tankShells.CountAlive() >= TankShellTuning.MaxActiveShells)
            return false;

        return !_tankShellBugEnabled || _shellsFiredThisWave <= SpawnTuning.MaxShellCount;
    }

    /// <summary>Takes one shell off the wave's count. Only a laser's kill does this (the fizzle bug, notes §53).</summary>
    public void CountShellDestroyed()
    {
        _shellsFiredThisWave--;
    }

    /// <summary>Counts one more shell fired this wave.</summary>
    public void CountShellFired()
    {
        _shellsFiredThisWave++;
    }
}
