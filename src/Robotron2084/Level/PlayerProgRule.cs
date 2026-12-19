using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level.Models;
using Robotron2084.Session.Models;

namespace Robotron2084.Level;

/// <summary>
///     Decides whether a brain that touches a player takes them, to turn them into a prog, instead of killing them (port
///     only, notes §158).
/// </summary>
/// <remarks>
///     A brain can take a player only when the chance is not NEVER, there are two players on the field and the other one is
///     alive, the brain is not already holding someone, and the player can be killed. Then the chance is rolled. No random
///     number is taken unless everything else allows it and the chance is neither NEVER nor ALWAYS, so a game without it
///     plays as before.
/// </remarks>
/// <param name="chance">How likely it is that a brain takes a player.</param>
/// <param name="random">Where the roll comes from.</param>
internal sealed class PlayerProgRule(PlayerProgChance chance, Random random)
{
    /// <summary>The range of the roll: a roll below the chance, in percent, takes the player.</summary>
    private const int PercentRange = 100;

    /// <summary>The chance of UNLIKELY, in percent.</summary>
    private const int UnlikelyPercent = 10;

    /// <summary>The chance of FIFTY-FIFTY, in percent.</summary>
    private const int FiftyFiftyPercent = 50;

    /// <summary>The chance of LIKELY, in percent.</summary>
    private const int LikelyPercent = 75;

    /// <summary>Says whether a brain that touches a player takes them.</summary>
    /// <param name="brain">The brain.</param>
    /// <param name="player">The player it touched.</param>
    /// <param name="players">Every player on the field.</param>
    public bool DoesBrainTakePlayer(Brain brain, Player player, PlayerList players)
    {
        if (!CanBrainTakePlayer(brain, player, players))
            return false;

        return chance switch
        {
            PlayerProgChance.Never => false,
            PlayerProgChance.Always => true,
            _ => random.Next(PercentRange) < GetPercent(chance)
        };
    }

    /// <summary>Gets a chance between NEVER and ALWAYS in percent.</summary>
    /// <param name="playerProgChance">The chance.</param>
    private static int GetPercent(PlayerProgChance playerProgChance)
    {
        return playerProgChance switch
        {
            PlayerProgChance.Unlikely => UnlikelyPercent,
            PlayerProgChance.FiftyFifty => FiftyFiftyPercent,
            PlayerProgChance.Likely => LikelyPercent,
            _ => throw new ArgumentOutOfRangeException(nameof(playerProgChance), playerProgChance, null)
        };
    }

    /// <summary>Says whether everything but the roll allows a brain to take a player.</summary>
    /// <param name="brain">The brain.</param>
    /// <param name="player">The player it touched.</param>
    /// <param name="players">Every player on the field.</param>
    private bool CanBrainTakePlayer(Brain brain, Player player, PlayerList players)
    {
        if (chance == PlayerProgChance.Never || players.Count < 2)
            return false;

        var isOtherPlayerOnPlayfield = players.Any(other => other != player && other.IsAlive());
        var canPlayerBeKilled = player.IsAlive() && !player.InvincibleForTesting;
        return isOtherPlayerOnPlayfield && canPlayerBeKilled && brain.IsAlive() && !brain.IsReprogramming();
    }
}
