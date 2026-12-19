namespace Robotron2084.Session.Models;

/// <summary>
///     How likely it is that a brain touching a player in a two-player simultaneous game takes them to turn into a prog,
///     instead of killing them (port only, notes §158). The stops run from the least likely to the most.
/// </summary>
public enum PlayerProgChance
{
    /// <summary>Never: a brain's touch always kills the player.</summary>
    Never,

    /// <summary>A small chance: one touch in ten.</summary>
    Unlikely,

    /// <summary>One touch in two.</summary>
    FiftyFifty,

    /// <summary>Three touches in four.</summary>
    Likely,

    /// <summary>Every touch.</summary>
    Always
}
