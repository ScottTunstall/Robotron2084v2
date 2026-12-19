namespace Robotron2084.States.Gameplay;

/// <summary>
///     The port's PAUSE toggle (notes §101) — port-only, the arcade has no pause. Pure and
///     unit-tested because it is an edge detector: the key is held while the player reaches
///     for the door, and a held key must not flap the game in and out of pause.
/// </summary>
public sealed class PauseToggle
{
    private bool _wasHeld;

    /// <summary>True while the game is paused.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Clears the latch when leaving the game (a new game starts unpaused).</summary>
    public void Reset()
    {
        IsPaused = false;
        _wasHeld = true; // swallowing the current state, so the key that left must be released
    }

    /// <summary>One tick: toggles when <paramref name="isPauseHeld" /> goes from up to down.</summary>
    public void Tick(bool isPauseHeld)
    {
        if (isPauseHeld && !_wasHeld)
            IsPaused = !IsPaused;

        _wasHeld = isPauseHeld;
    }
}
