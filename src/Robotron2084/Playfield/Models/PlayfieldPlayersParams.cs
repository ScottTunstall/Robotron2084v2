using Robotron2084.Session.Models;

namespace Robotron2084.Playfield.Models;

/// <summary>Who is on a playfield: the first player, a second one in a two-player simultaneous game, and whether they can be killed.</summary>
public sealed record PlayfieldPlayersParams
{
    /// <summary>Makes the parameters for the players on a playfield.</summary>
    /// <param name="firstPlayer">Player 1's controls, lives and score.</param>
    /// <param name="secondPlayer">
    ///     The second player of a two-player simultaneous game, or null for a playfield with one player. With two, each starts a
    ///     little to one side of the middle, scores for their own kills and rescues, and comes back after a death while the
    ///     other plays on.
    /// </param>
    /// <param name="invincibleForTesting">True for the playtest player, who cannot be killed.</param>
    /// <param name="playerProgChance">
    ///     How likely it is that a brain turns a player into a prog when two players are on the field (notes §158).
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="firstPlayer" /> is null.</exception>
    public PlayfieldPlayersParams(PlayerStateParams firstPlayer, PlayerStateParams? secondPlayer = null, bool invincibleForTesting = true,
        PlayerProgChance playerProgChance = PlayerProgChance.Never)
    {
        ArgumentNullException.ThrowIfNull(firstPlayer);

        FirstPlayer = firstPlayer;
        SecondPlayer = secondPlayer;
        InvincibleForTesting = invincibleForTesting;
        PlayerProgChance = playerProgChance;
    }

    /// <summary>Player 1's controls, lives and score.</summary>
    public PlayerStateParams FirstPlayer { get; }

    /// <summary>The second player's, or null for a playfield with one player.</summary>
    public PlayerStateParams? SecondPlayer { get; }

    /// <summary>True for the playtest player, who cannot be killed.</summary>
    public bool InvincibleForTesting { get; }

    /// <summary>How likely it is that a brain turns a player into a prog (notes §158).</summary>
    public PlayerProgChance PlayerProgChance { get; }
}
