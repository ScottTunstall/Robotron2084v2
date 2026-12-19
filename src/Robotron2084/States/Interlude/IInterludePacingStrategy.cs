namespace Robotron2084.States.Interlude;

/// <summary>Sets how fast the interlude moves and when each of its phases ends.</summary>
internal interface IInterludePacingStrategy
{
    /// <summary>Counts a move made before the first tick against the first phase.</summary>
    /// <param name="pixels">How far the figures moved, in port pixels.</param>
    void CoverEntryStep(int pixels);

    /// <summary>Whether the current phase is over.</summary>
    /// <param name="haveLeftScreen">Whether the phase's figures have all left the screen.</param>
    bool HasPhaseEnded(bool haveLeftScreen);

    /// <summary>Moves on from the family's flight to the brain chase.</summary>
    void StartChasePhase();

    /// <summary>Moves the phase on by a tick.</summary>
    /// <returns>How far the figures move this tick, in port pixels.</returns>
    int TakeStep();
}
