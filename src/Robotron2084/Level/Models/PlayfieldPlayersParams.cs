namespace Robotron2084.Level.Models;

/// <summary>Who is on a playfield: the first player, a second one in a two-player simultaneous game, and whether they can be killed.</summary>
/// <param name="FirstPlayer">Player 1's controls, lives and score.</param>
/// <param name="SecondPlayer">
///     The second player of a two-player simultaneous game, or null for a playfield with one player. With two, each starts a
///     little to one side of the middle, scores for their own kills and rescues, and comes back after a death while the
///     other plays on.
/// </param>
/// <param name="InvincibleForTesting">True for the playtest player, who cannot be killed.</param>
public sealed record PlayfieldPlayersParams(PlayerStateParams FirstPlayer, PlayerStateParams? SecondPlayer = null, bool InvincibleForTesting = true);
