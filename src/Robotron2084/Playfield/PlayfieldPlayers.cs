using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Input;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.WaveStart;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>The players on the playfield, one or two, with the lasers, score and controls of each.</summary>
/// <remarks>
///     What belongs to one player alone is in their <see cref="PlayerState" />. What is here needs every player at once: who
///     is nearest to a robot, whose laser it is, and whether a dead player may come back. It sits beside
///     <see cref="PlayfieldEntities" />, which holds everything else on the playfield.
/// </remarks>
internal sealed class PlayfieldPlayers
{
    private readonly PlayField _playField;

    /// <summary>
    ///     Every kind of enemy with each player's lasers in turn, in the order the hits are looked for. It is worked out once, so that
    ///     the search on every tick makes no new lists.
    /// </summary>
    private readonly ImmutableArray<(EnemyKindRow EnemyKindRow, LaserSlots LaserSlots)> _laserTargets;

    /// <summary>Whether a brain that touches a player takes them, to turn them into a prog (notes §158).</summary>
    private readonly PlayerProgRule _playerProgRule;

    /// <summary>One state for each player, player 1's first.</summary>
    private readonly List<PlayerState> _playerStates = [];

    /// <summary>
    ///     Puts the players on the playfield: player 1 in the middle, or, with a second player, each a little to one side of
    ///     it, player 1 on the left.
    /// </summary>
    /// <param name="playField">The playfield the players are on.</param>
    /// <param name="playerStart">The middle of the playfield.</param>
    /// <param name="playersParams">The players, with their controls, lives and score, and whether they can be killed.</param>
    public PlayfieldPlayers(PlayField playField, IntVector2 playerStart, PlayfieldPlayersParams playersParams)
    {
        _playField = playField;
        _playerProgRule = new PlayerProgRule(playersParams.PlayerProgChance, playField.EntityParams.Random);

        var startOffset = playersParams.SecondPlayer is null
            ? IntVector2.Zero
            : new IntVector2(ScreenSize.ToPortPixelsFromArcadePixels(PlayerTuning.SimultaneousStartOffsetArcadePixels), 0);
        Add(playersParams.FirstPlayer, 1, playerStart - startOffset, playersParams.InvincibleForTesting);
        if (playersParams.SecondPlayer is { } secondPlayer)
            Add(secondPlayer, 2, playerStart + startOffset, playersParams.InvincibleForTesting);

        _laserTargets = [.. EnemyKinds.All.SelectMany(_ => _playerStates, (enemyKindRow, playerState) => (enemyKindRow, playerState.LaserSlots))];
    }

    /// <summary>Player 1's state. Player 1 is on every playfield.</summary>
    public PlayerState FirstPlayerState => _playerStates[0];

    /// <summary>Every player, player 1 first: one, or two in a two-player simultaneous game.</summary>
    public PlayerList Players { get; } = [];

    /// <summary>Moves every player and their lasers on by one tick.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void Update(GameTime gameTime)
    {
        foreach (var playerState in _playerStates)
            playerState.Update(gameTime, _playField);
    }

    /// <summary>Moves on the effect that forms each player out of strips at the start of the wave.</summary>
    /// <param name="waveStartSequence">The time at the start of the wave.</param>
    /// <param name="clip">The inside of the wall, which the strips are kept to.</param>
    public void UpdateAppear(WaveStartSequence waveStartSequence, StripClip clip)
    {
        // A player taken out of play (out of lives in a simultaneous game) does not appear.
        foreach (var playerState in _playerStates.Where(playerState => !playerState.Player.IsDead()))
            playerState.Appear.Update(waveStartSequence, playerState.Player, _playField.PlayfieldEntities, clip);
    }

    /// <summary>
    ///     Port only: in a simultaneous game, brings a player who has finished dying back to their start point after a
    ///     short wait, if they have a life left. The other player plays on meanwhile. A player a brain took comes back at
    ///     once, with no wait, as soon as the prog they were turned into is gone, or the other player is not on the
    ///     playfield to shoot it (notes §158).
    /// </summary>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Runs on every tick: LINQ would make an iterator each time.")]
    public void BringBackDeadPlayers()
    {
        if (_playerStates.Count == 1)
            return;

        foreach (var playerState in _playerStates)
            if (playerState.Player.IsDead())
                BringBackWhenDue(playerState);
    }

    /// <summary>Draws every player.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        foreach (var playerState in _playerStates)
            playerState.Player.Draw(spriteBatch);
    }

    /// <summary>Draws every player's lasers.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void DrawLasers(SpriteBatch spriteBatch)
    {
        foreach (var playerState in _playerStates)
            playerState.LaserSlots.Draw(spriteBatch);
    }

    /// <summary>
    ///     Gets where the player that a robot at <paramref name="from" /> goes for is: the nearest living player. With one
    ///     player on the playfield it is always that player, alive or not, as in the arcade.
    /// </summary>
    /// <param name="from">Where the robot is.</param>
    /// <returns>The player's top-left corner.</returns>
    /// <remarks>Port only, for the two-player simultaneous game: each robot goes for whichever player is nearer.</remarks>
    public IntVector2 GetNearestPlayerPosition(IntVector2 from)
    {
        if (Players.Count == 1)
            return Players[0].Position;

        return (Players.FindNearestAlivePlayer(from) ?? Players.GetNearestPlayers(from)[0]).Position;
    }

    /// <summary>
    ///     Gets where the nearest living player is, leaving one player out: the one a prog used to be, so that it goes for
    ///     the other (port only, notes §158). With no other player alive, or none to leave out, it is
    ///     <see cref="GetNearestPlayerPosition(IntVector2)" />.
    /// </summary>
    /// <param name="from">Where the robot is.</param>
    /// <param name="playerLeftOut">The player not to go for, or null.</param>
    /// <returns>The player's top-left corner.</returns>
    public IntVector2 GetNearestPlayerPosition(IntVector2 from, Player? playerLeftOut)
    {
        if (playerLeftOut is null)
            return GetNearestPlayerPosition(from);

        return Players.FindNearestAlivePlayer(from, playerLeftOut)?.Position ?? GetNearestPlayerPosition(from);
    }

    /// <summary>Gets how many family members the players have rescued on this playfield, both players together.</summary>
    public int GetRescuedFamilyCount()
    {
        return _playerStates.Sum(playerState => playerState.RescuesThisPlayfield);
    }

    /// <summary>
    ///     Says whether the only player is dying, which stops the robots. In a two-player simultaneous game it is never
    ///     true, since the other player plays on.
    /// </summary>
    public bool IsOnlyPlayerDying()
    {
        return Players.Count == 1 && Players[0].IsDying();
    }

    /// <summary>Gets where a player's moves come from.</summary>
    /// <param name="player">The player.</param>
    public IPlayerInputSource GetInputSource(Player player)
    {
        return GetState(player).PlayerInputSource;
    }

    /// <summary>Gets a player's state.</summary>
    /// <param name="player">The player.</param>
    public PlayerState GetState(Player player)
    {
        // A loop, not LINQ: this is asked on every tick, and a lambda would use player.
        foreach (var playerState in _playerStates)
            if (playerState.Player == player)
                return playerState;

        throw new ArgumentException("The player is not on this playfield.", nameof(player));
    }

    /// <summary>Fires one of a player's lasers, if one of their four slots is free.</summary>
    /// <param name="player">The player firing.</param>
    /// <param name="position">Where the laser starts.</param>
    /// <param name="direction">The way it flies.</param>
    /// <returns>True when a laser was fired.</returns>
    public bool TryFireLaser(Player player, IntVector2 position, Direction8 direction)
    {
        return GetState(player).TryFireLaser(position, direction);
    }

    /// <summary>Takes every player's lasers off the playfield at once.</summary>
    public void KillLasers()
    {
        foreach (var laser in GetActiveLasers().ToList())
            laser.Kill();
    }

    /// <summary>Lists every player's lasers that are in flight.</summary>
    public IEnumerable<PlayerLaser> GetActiveLasers()
    {
        return _playerStates.SelectMany(playerState => playerState.LaserSlots);
    }

    /// <summary>Gets the player whose laser it is.</summary>
    /// <param name="laser">A laser in flight.</param>
    /// <returns>The player who fired it.</returns>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked during play: a LINQ lambda would capture the laser and make a delegate on every call.")]
    public Player GetLaserOwner(PlayerLaser laser)
    {
        foreach (var playerState in _playerStates)
            if (playerState.OwnsLaser(laser))
                return playerState.Player;

        throw new ArgumentException("No player on this playfield fired the laser.", nameof(laser));
    }

    /// <summary>Finds what the players' lasers hit, kind by kind in <see cref="EnemyKinds.All" />'s order.</summary>
    /// <returns>The hits, found one at a time. A laser cannot hit two things in one tick.</returns>
    /// <remarks>What a hit does to a robot, the sound it makes and its score all come from the kind's own row.</remarks>
    public IEnumerable<LaserHitResult> GetLaserHits()
    {
        foreach (var (enemyKindRow, laserSlots) in _laserTargets)
            foreach (var hit in laserSlots.GetHits(enemyKindRow, _playField.PlayfieldEntities))
                yield return hit;
    }

    /// <summary>
    ///     Finds each player's laser that hits the other player while a brain holds them (port only, notes §158). A laser
    ///     never hits its own player.
    /// </summary>
    /// <returns>The hits, found one at a time.</returns>
    public IEnumerable<LaserHitHeldPlayerResult> GetHeldPlayerHits()
    {
        foreach (var playerState in _playerStates)
        {
            PlayerList others = Players.GetPlayersExcept(playerState.Player);
            foreach (var hit in playerState.LaserSlots.GetHeldPlayerHits(others))
                yield return hit;
        }
    }

    /// <summary>
    ///     A brain has touched a player: in a two-player simultaneous game it may take them, to turn them into a prog,
    ///     instead of killing them (port only, notes §158).
    /// </summary>
    /// <param name="brain">The brain.</param>
    /// <param name="player">The player it touched.</param>
    /// <returns>True when the brain took the player. Otherwise nothing has happened, and the player is to be killed.</returns>
    public bool TryLetBrainTakePlayer(Brain brain, Player player)
    {
        if (!_playerProgRule.DoesBrainTakePlayer(brain, player, Players))
            return false;

        brain.BeginReprogramming(player, _playField.GetPlayfieldBounds());
        GetState(player).RecordTakenByBrain();
        return true;
    }

    /// <summary>Leaves out the effect that forms each player out of strips (test hook).</summary>
    internal void SkipAppear()
    {
        foreach (var playerState in _playerStates)
            playerState.Appear.Skip();
    }

    /// <summary>Puts one player on the playfield, with their own lasers.</summary>
    /// <param name="playerStateParams">Their controls, lives and score.</param>
    /// <param name="number">Which player they are: 1 or 2.</param>
    /// <param name="startPosition">Where they start, and where they come back to after a death.</param>
    /// <param name="isInvincible">True for the playtest player, who cannot be killed.</param>
    private void Add(PlayerStateParams playerStateParams, int number, IntVector2 startPosition, bool isInvincible)
    {
        var entityParams = _playField.EntityParams;
        var player = new Player(entityParams, startPosition, playerStateParams.LivesCounter) { InvincibleForTesting = isInvincible, Number = number };
        Players.Add(player);
        _playerStates.Add(new PlayerState(player, playerStateParams, new LaserSlots(entityParams), startPosition));
    }

    /// <summary>Brings a dead player back if it is time, telling their state what the rest of the playfield is doing.</summary>
    /// <param name="playerState">The dead player's state.</param>
    private void BringBackWhenDue(PlayerState playerState)
    {
        var player = playerState.Player;
        var isOwnProgLoose = _playField.PlayfieldEntities.Progs.FindFirstAlive(prog => prog.FormerPlayer == player) is not null;
        var isOtherPlayerOnPlayfield = Players.FindFirstAlive(other => other != player) is not null;
        playerState.BringBackWhenDue(isOwnProgLoose, isOtherPlayerOnPlayfield);
    }
}
