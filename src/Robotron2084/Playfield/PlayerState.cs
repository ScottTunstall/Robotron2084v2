using Microsoft.Xna.Framework;
using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Input;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.WaveStart;
using Robotron2084.Session;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>
///     One player's state on the playfield: the player, and what belongs to that player alone. A one-player playfield has
///     one; a two-player simultaneous playfield has two.
/// </summary>
/// <param name="player">The player.</param>
/// <param name="playerStateParams">The player's controls, lives and score.</param>
/// <param name="laserSlots">The player's lasers in flight. Each player has their own four.</param>
/// <param name="startPosition">Where the player starts the wave, and where they come back after a death.</param>
internal sealed class PlayerState(
    Player player,
    PlayerStateParams playerStateParams,
    LaserSlots laserSlots,
    IntVector2 startPosition)
{
    /// <summary>
    ///     How many ticks are left before a player who has died comes back on the playfield, or null when they are not
    ///     waiting to. Only a two-player simultaneous playfield brings a player back.
    /// </summary>
    private int? _rejoinTicksRemaining;

    /// <summary>
    ///     True from when a brain takes the player until they come back on the playfield (port only, notes §158). Such a
    ///     player comes back at once, with no wait, unless the prog they were turned into is still loose for the other
    ///     player to shoot.
    /// </summary>
    private bool _wasTakenByBrain;

    /// <summary>Forms the player out of strips at the start of the wave.</summary>
    public PlayerAppear Appear { get; } = new();

    /// <summary>The player's lasers in flight.</summary>
    public LaserSlots LaserSlots { get; } = laserSlots;

    /// <summary>The player.</summary>
    public Player Player { get; } = player;

    /// <summary>Where the player's moves come from.</summary>
    public IPlayerInputSource PlayerInputSource { get; } = playerStateParams.PlayerInputSource;

    /// <summary>
    ///     How many family members the player has rescued since the wave began or they last came back on the playfield. It
    ///     picks the bonus for their next rescue.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>SAVCNT</c>, which a death clears; here each player has their own. <c>RRG23.ASM</c>
    ///             <c>PLINIT</c> clears it as each wave starts.
    ///         </item>
    ///         <item>Disassembly: <c>number_of_family_members_saved</c> ($988D).</item>
    ///     </list>
    /// </remarks>
    public int RescuesThisLife { get; private set; }

    /// <summary>How many family members the player has rescued on this playfield. Coming back after a death does not clear it.</summary>
    public int RescuesThisPlayfield { get; private set; }

    /// <summary>The player's score board.</summary>
    public ScoreBoard ScoreBoard { get; } = playerStateParams.ScoreBoard;

    /// <summary>Moves the player and their lasers on by one tick, and plays the sound of a laser the player fires.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    /// <param name="playField">The playfield the player is on.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        Player.Update(gameTime, playField);
        // RRG23 LSPROC asks for LASSND as each laser starts (R5 $3221).
        if (Player.FiredLaserThisUpdate)
            playField.PlaySoundFrom(SoundTables.PlayerLaser, Player.GetBounds());

        LaserSlots.Update(gameTime, playField);
    }

    /// <summary>Adds to the player's score, and gives them a spare life with its sound if the score has earned one.</summary>
    /// <param name="value">The points to add.</param>
    /// <remarks>Disassembly: the score routine at <c>$DBF9</c>.</remarks>
    public void AwardScore(int value)
    {
        if (!ScoreBoard.Add(value))
            return;

        Player.AddLife();
        Sound.Play(SoundTables.Replay);
    }

    /// <summary>Adds a rescue's bonus to the player's score, and gives them a spare life if it earns one.</summary>
    /// <param name="rescues">How many family members they have now rescued this life.</param>
    public void AwardRescueBonus(int rescues)
    {
        if (ScoreBoard.Add(ScoreValues.RescueBonus(rescues)))
            Player.AddLife();
    }

    /// <summary>Counts one more family member rescued by the player this life.</summary>
    /// <returns>How many the player has now rescued this life.</returns>
    /// <remarks>Original source: <c>SAVCNT</c>; here each player has their own.</remarks>
    public int CountRescuedFamilyMembers()
    {
        RescuesThisPlayfield++;
        RescuesThisLife++;
        return RescuesThisLife;
    }

    /// <summary>Fires one of the player's lasers, if one of their four slots is free.</summary>
    /// <param name="position">Where the laser starts.</param>
    /// <param name="direction">The way it flies.</param>
    /// <returns>True when a laser was fired.</returns>
    public bool TryFireLaser(IntVector2 position, Direction8 direction)
    {
        if (!LaserSlots.HasFreeSlot())
            return false;

        LaserSlots.Fire(position, direction);
        return true;
    }

    /// <summary>Says whether a laser in flight is one of this player's.</summary>
    /// <param name="laser">The laser.</param>
    public bool OwnsLaser(PlayerLaser laser)
    {
        return LaserSlots.Contains(laser);
    }

    /// <summary>Records that a brain has taken the player, to turn them into a prog (port only, notes §158).</summary>
    public void RecordTakenByBrain()
    {
        _wasTakenByBrain = true;
    }

    /// <summary>
    ///     Brings the player back to their start point, if they have finished dying, have a life left and their wait is
    ///     over. A player a brain took has no wait, but stays off while the prog they were turned into must be dealt with
    ///     (port only, notes §158).
    /// </summary>
    /// <param name="isOwnProgLoose">True while the prog the player was turned into is still on the playfield.</param>
    /// <param name="isOtherPlayerOnPlayfield">True when the other player is alive, so can shoot that prog.</param>
    public void BringBackWhenDue(bool isOwnProgLoose, bool isOtherPlayerOnPlayfield)
    {
        if (!Player.IsDead() || Player.Lives <= 0)
            return;

        if (_wasTakenByBrain)
        {
            RejoinAfterBrain(isOwnProgLoose, isOtherPlayerOnPlayfield);
            return;
        }

        // The wait starts on the tick the player finishes dying.
        if (_rejoinTicksRemaining is null)
        {
            _rejoinTicksRemaining = PlayerTuning.RejoinDelayTicks;
            return;
        }

        _rejoinTicksRemaining--;
        if (_rejoinTicksRemaining <= 0)
            Rejoin();
    }

    /// <summary>Brings back a player that a brain took, unless the prog they became is loose while the other player is still on the playfield.</summary>
    /// <param name="isOwnProgLoose">True while the prog this player became is alive.</param>
    /// <param name="isOtherPlayerOnPlayfield">True while the other player is alive.</param>
    private void RejoinAfterBrain(bool isOwnProgLoose, bool isOtherPlayerOnPlayfield)
    {
        if (!isOwnProgLoose || !isOtherPlayerOnPlayfield)
            Rejoin();
    }

    /// <summary>
    ///     Puts the player back on the playfield at their start point. They are protected for a while, and blink, because
    ///     every enemy is still there.
    /// </summary>
    private void Rejoin()
    {
        Player.Rejoin(startPosition);
        Player.ProtectAfterDeath();
        RescuesThisLife = 0;
        _rejoinTicksRemaining = null;
        _wasTakenByBrain = false;
    }
}
