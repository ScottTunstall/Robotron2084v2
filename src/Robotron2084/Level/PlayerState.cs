using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Input;
using Robotron2084.Score;

namespace Robotron2084.Level;

/// <summary>
///     One player's state on the field: the player, and what belongs to that player alone. A one-player field has one;
///     a two-player simultaneous field has two.
/// </summary>
/// <param name="player">The player.</param>
/// <param name="playerInputSource">Where the player's moves come from.</param>
/// <param name="scoreBoard">The player's score board, which their kills and rescues add to.</param>
/// <param name="laserSlots">The player's lasers in flight. Each player has their own three.</param>
/// <param name="startPosition">Where the player starts the wave, and where they come back after a death.</param>
internal sealed class PlayerState(
    Player player,
    IPlayerInputSource playerInputSource,
    ScoreBoard scoreBoard,
    LaserSlots laserSlots,
    IntVector2 startPosition)
{
    /// <summary>Forms the player out of strips at the start of the wave.</summary>
    public PlayerAppear Appear { get; } = new();

    /// <summary>The player's lasers in flight.</summary>
    public LaserSlots LaserSlots { get; } = laserSlots;

    /// <summary>The player.</summary>
    public Player Player { get; } = player;

    /// <summary>Where the player's moves come from.</summary>
    public IPlayerInputSource PlayerInputSource { get; } = playerInputSource;

    /// <summary>
    ///     How many ticks are left before a player who has died comes back on the field, or null when they are not waiting
    ///     to. Only a two-player simultaneous field brings a player back.
    /// </summary>
    public int? RejoinTicksRemaining { get; set; }

    /// <summary>
    ///     How many family members the player has rescued since the wave began or they last came back on the field. It
    ///     picks the bonus for their next rescue.
    /// </summary>
    /// <remarks>Original source: <c>SAVCNT</c>, which a death clears; here each player has their own.</remarks>
    public int RescuesThisLife { get; set; }

    /// <summary>The player's score board.</summary>
    public ScoreBoard ScoreBoard { get; } = scoreBoard;

    /// <summary>Where the player starts the wave, and where they come back after a death.</summary>
    public IntVector2 StartPosition { get; } = startPosition;
}
