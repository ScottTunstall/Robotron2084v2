namespace Robotron2084.Session.Models;

/// <summary>How many people are playing, and whether two of them play together or take turns.</summary>
/// <remarks>
///     Two players either take turns (<see cref="TwoPlayerAlternate" />) or share the field
///     (<see cref="TwoPlayerSimultaneous" />), each with their own controls (notes §101).
/// </remarks>
public enum GameMode
{
    /// <summary>One player.</summary>
    OnePlayer,

    /// <summary>Two players who take turns, each keeping their own score, lives and wave.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>PLEND</c>, which passes the
    ///             turn on when a life is lost
    ///         </item>
    ///         <item>Disassembly: <c>POST_PLAYER_DEATH_WAVE_ADJUST</c> ($3130) and <c>SWAP_CURRENT_PLAYER</c> ($3189)</item>
    ///     </list>
    /// </remarks>
    TwoPlayerAlternate,

    /// <summary>
    ///     Two players on the field at the same time, player 2 drawn in their own colours. Each scores for their own
    ///     kills and rescues, and a player's laser cannot hurt the other player. A player who dies comes back on the same
    ///     wave after a short wait while the other plays on; a player out of lives drops out, and the game ends when both
    ///     are out. A cleared wave moves both players on together.
    /// </summary>
    /// <remarks>Port only (notes §101).</remarks>
    TwoPlayerSimultaneous
}
