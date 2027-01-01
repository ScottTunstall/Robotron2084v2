using Robotron2084.Core.Models;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;

namespace Robotron2084.Entities.Players;

/// <summary>The players: one, or two in a two-player simultaneous game, player 1 first.</summary>
/// <remarks>
///     Port only: the arcade keeps no list of players, as each player's state is held in fixed places. This list gives
///     anything that returns several players one type to return, and holds the questions that are only about players.
/// </remarks>
public sealed class PlayerList : EntityList<Player>
{
    /// <summary>Lists the players who are alive, and so can move, shoot, rescue and be hit.</summary>
    public PlayerList GetAlivePlayers()
    {
        return [.. this.Where(player => player.IsAlive())];
    }

    /// <summary>Lists the players, alive or not, leaving one out.</summary>
    /// <param name="playerLeftOut">The player not to list.</param>
    public PlayerList GetPlayersExcept(Player playerLeftOut)
    {
        return [.. this.Where(player => player != playerLeftOut)];
    }

    /// <summary>Lists the players who can be killed just now: alive, and not invincible.</summary>
    public PlayerList GetPlayersThatCanBeHurt()
    {
        return [.. this.Where(player => player.IsAlive() && !player.IsInvincible())];
    }

    /// <summary>Lists the players who are alive and protected after a death.</summary>
    public PlayerList GetInvinciblePlayers()
    {
        return [.. this.Where(player => player.IsAlive() && player.IsInvincible())];
    }

    /// <summary>Lists the players who have begun to die.</summary>
    public PlayerList GetDyingPlayers()
    {
        return [.. this.Where(player => player.IsDying())];
    }

    /// <summary>Makes every player invincible or not, for testing (the developer key).</summary>
    /// <param name="isInvincible">True to make the players invincible.</param>
    public void SetInvincibleForTesting(bool isInvincible)
    {
        foreach (var player in this)
            player.InvincibleForTesting = isInvincible;
    }

    /// <summary>Says whether a player other than the one given is playing their death fade.</summary>
    /// <param name="player">The player to leave out.</param>
    public bool HasAnotherInDeathFade(Player player)
    {
        return this.Any(other => other != player && other.IsInDeathFade());
    }

    /// <summary>Lists the players who have no lives left.</summary>
    public PlayerList GetPlayersWithNoLivesRemaining()
    {
        return [.. this.Where(player => player.Lives <= 0)];
    }

    /// <summary>Lists the players who are dead and have no lives left.</summary>
    public PlayerList GetDeadPlayersWithNoLivesRemaining()
    {
        return [.. this.Where(player => player.IsDead() && player.Lives <= 0)];
    }

    /// <summary>Finds the living player nearest a point, in a straight line. The first in the list wins a tie.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <param name="playerLeftOut">A player not to find, or null.</param>
    /// <returns>The player, or null when no other player is alive.</returns>
    public Player? FindNearestAlivePlayer(IntVector2 from, Player? playerLeftOut = null)
    {
        // A loop, not LINQ: robots ask this on every beat.
        Player? nearest = null;
        foreach (var player in this)
        {
            if (!player.IsAlive() || player == playerLeftOut)
                continue;

            nearest = GetNearer(player, nearest, from);
        }

        return nearest;
    }

    /// <summary>Lists the players nearest a point. It holds more than one only when they are all the same distance away.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The nearest players, in list order. It is empty when the list is.</returns>
    public PlayerList GetNearestPlayers(IntVector2 from)
    {
        if (Count == 0)
            return [];

        var nearestDistance = this.Min(player => IntVector2.ComputeDistanceSquared(player.Position, from));
        return [.. this.Where(player => IntVector2.ComputeDistanceSquared(player.Position, from) == nearestDistance)];
    }

    /// <summary>Finds the electrodes the players who can be hurt are walking onto, player by player.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>One result for each player who touches an electrode, found one at a time.</returns>
    internal IEnumerable<PlayerHitElectrodeResult> GetElectrodeHits(ElectrodeList electrodes)
    {
        foreach (var player in GetPlayersThatCanBeHurt())
            if (player.GetElectrodeHit(electrodes) is { } hit)
                yield return hit;
    }

    /// <summary>Finds the enemies touching the players who are protected after a death, player by player.</summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>One result for each enemy touching a protected player, found one at a time.</returns>
    internal IEnumerable<EnemyTouchedInvinciblePlayerResult> GetEnemiesTouchingInvinciblePlayers(PlayfieldEntities playfieldEntities)
    {
        foreach (var player in GetInvinciblePlayers())
            foreach (var touch in player.GetEnemiesTouchingWhileInvincible(playfieldEntities))
                yield return touch;
    }

    /// <summary>Finds the deadly thing touching each player who can be hurt, player by player.</summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>One result for each player touching something deadly, found one at a time.</returns>
    internal IEnumerable<PlayerTouchedDeadThingResult> GetDeadlyTouches(PlayfieldEntities playfieldEntities)
    {
        foreach (var player in GetPlayersThatCanBeHurt())
            if (player.GetDeadlyTouch(playfieldEntities) is { } touch)
                yield return touch;
    }

    /// <summary>Gets whichever of two players is nearer a point.</summary>
    /// <param name="player">The player.</param>
    /// <param name="nearest">The nearest so far, or null when none has been found.</param>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The player when it is nearer or is the first, or the nearest so far.</returns>
    private static Player GetNearer(Player player, Player? nearest, IntVector2 from)
    {
        if (nearest is null)
            return player;

        var distanceSquared = IntVector2.ComputeDistanceSquared(player.Position, from);
        return distanceSquared < IntVector2.ComputeDistanceSquared(nearest.Position, from) ? player : nearest;
    }
}
