namespace Robotron2084.States.NotAiSlop.Models;

/// <summary>What is happening on the NOT AI SLOP screen, in the order it happens.</summary>
internal enum NotAiSlopPhase
{
    /// <summary>The brain is walking in from the right with the last letter in its hand.</summary>
    CarryingLetter,

    /// <summary>The brain is standing at the end of the line, lowering the letter into its place.</summary>
    PuttingLetterDown,

    /// <summary>The letter is in its place, and the brain is standing still, facing the player.</summary>
    StandingStill
}
