using Robotron2084.Entities.Collections;

namespace Robotron2084.Entities.Missiles.TankShells;

/// <summary>The shells the tanks have fired.</summary>
public sealed class TankShellList : EntityList<TankShell>
{
    /// <summary>Gets the shells that bounced off a wall in the last tick.</summary>
    /// <returns>Those shells, in the list's order.</returns>
    public IReadOnlyList<TankShell> GetBouncedThisUpdate()
    {
        // A loop, not LINQ: this is asked on every tick, and a list is made only when a shell has bounced.
        List<TankShell>? bounced = null;
        foreach (var shell in this)
            if (shell.BouncedThisUpdate)
                (bounced ??= []).Add(shell);

        if (bounced is null)
            return [];

        return bounced;
    }
}
