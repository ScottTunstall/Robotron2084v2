namespace Robotron2084.Audio.Synthesis.Models;

/// <summary>What the singing sound changes at the end of a cycle of its wave.</summary>
internal enum SingStep
{
    /// <summary>Nothing: the next cycle is the same as this one.</summary>
    None,

    /// <summary>The pitch.</summary>
    Pitch,

    /// <summary>The loudness.</summary>
    Loudness
}
