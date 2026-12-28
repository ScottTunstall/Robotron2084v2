using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.Walls;
using Robotron2084.Session;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Players;

/// <summary>
///     The player is the hero the person plays as: it moves around, shoots at enemies, and can be killed and brought
///     back to try again.
/// </summary>
/// <seealso cref="PlayField" />
/// <seealso cref="PlayerLaser" />
/// <remarks>
///     It has no <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_deathArcadeFrameTimer" /> times the stages of its death,
///     <see cref="_walkAnimationCountUp" /> counts the ticks each animation frame is shown, and
///     <see cref="_invincibilityFlickerTicks" /> counts the <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> of its blinking.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRF.ASM</c>, routine <c>PLAYER</c> (called every interrupt; see also
///             <c>PDEATH</c>, and RRG23.ASM's <c>LTAB</c> table of where each shot starts)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$2FD0</c> (<c>MOVE_PLAYER</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.PlayerKilled" /> and <see cref="GameEventKind.ExtraLifeAwarded" /> to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Player : IEntity, IAnimationFrameSource, IBrainVictim
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> of walking each
    ///     animation frame is shown for.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRF.ASM</c> <c>PLAYER</c>. The routine runs once each redraw of the screen, and counts up to
    ///             this while the player moves; the next animation frame shows when the count starts again from 0. A
    ///             player standing still does not count.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c>, <c>$300B</c> to <c>$302E</c>.</item>
    ///     </list>
    /// </remarks>
    internal const int WalkAnimationIntervalTicks = 2;

    /// <summary>
    ///     How big the player is, in port pixels. It is the size of the player's sprite.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PLAYER</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c> (<c>$2FD0</c>).</item>
    ///     </list>
    ///     The arcade tells what the player touches from the player's sprite, not from a
    ///     square of a fixed size.
    /// </remarks>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Height));

    /// <summary>The order each walk shows its three animation frames in: first, second, first, third.</summary>
    private static readonly int[] WalkCycle = { 0, 1, 0, 2 };

    private readonly ArcadeFrameTimer _deathArcadeFrameTimer = new();
    private readonly IContactTestStrategy _contactTestStrategy;
    private readonly IGameEvents _gameEvents;
    private readonly LaserFireTimer _laserFireTimer = new();
    private readonly LivesCounter _livesCounter;
    private readonly Random _random;
    private readonly TextureSet _textureSet;

    private int _deathFadeIndex;

    private int _deathFlashIterationsRemaining = PlayerTuning.PlayerDeathFlashIterations;

    private int _deathFlashPaletteIndex = PlayerTuning.PlayerDeathWhitePaletteIndex;

    // Which stage of the death animation is playing: a white flash, a coloured flash, or the fade to black (ROM: RRX7.ASM).
    private PlayerDeathPhase _deathStage = PlayerDeathPhase.White;

    private int _invincibilityFlickerTicks;

    private int _invincibilityTicksRemaining;

    private IntVector2 _position;

    /// <summary>
    ///     How many ticks of walking the animation frame showing has been shown for, counting from 0 and starting
    ///     again at <see cref="WalkAnimationIntervalTicks" />. The first animation frame has already been shown for one.
    /// </summary>
    private int _walkAnimationCountUp = 1;

    private int _walkCycleIndex;

    // The Player starts on the first animation frame for walking down.
    private WalkSequence _walkSequence = GetWalkSequence(Direction8.Down);

    /// <summary>Makes the player at <paramref name="startPosition" />.</summary>
    /// <param name="entityParams">
    ///     What the player shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick the colours of the death animation.
    /// </param>
    /// <param name="startPosition">Where the player's top-left corner is.</param>
    /// <param name="livesCounter">The player's count of lives. Each death takes one off, and each spare life adds one.</param>
    public Player(
        EntityParams entityParams,
        IntVector2 startPosition,
        LivesCounter livesCounter)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _contactTestStrategy = entityParams.ContactTestStrategy;
        _position = startPosition;
        _random = entityParams.Random;
        ArgumentNullException.ThrowIfNull(livesCounter);
        _livesCounter = livesCounter;
    }

    /// <summary>The way the player faces. It is the last way the player moved, not the way the player is shooting.</summary>
    public Direction8 FacingDirection { get; private set; } = Direction8.Up;

    /// <summary>The way the player moved on the last update, or null when they stood still or something stopped them. Port only.</summary>
    public Direction8? MovingDirection { get; private set; }

    /// <summary>True when the player fired a laser on this update.</summary>
    public bool FiredLaserThisUpdate { get; private set; }

    /// <summary>
    ///     A testing aid that is not meant to stay. While it is on, <see cref="Kill" /> does nothing, so the player
    ///     cannot be killed.
    /// </summary>
    /// <remarks>
    ///     Each player has its own setting. The attract-mode demo leaves it off, so the demo's player can still
    ///     be killed as the arcade's can.
    /// </remarks>
    public bool InvincibleForTesting { get; set; } = PlayerTuning.PlayerInvincibleForTesting;

    /// <summary>
    ///     True while a brain holds the player to turn them into a prog (port only, notes §158). They are dying, but play
    ///     no death animation: the brain shakes them until they become a prog, or until they are lost.
    /// </summary>
    public bool IsBeingReprogrammed { get; private set; }

    /// <summary>Alive, then Dying while the death animation plays, then Dead until the player comes back to life.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRX7.ASM</c> <c>PDTHV</c>, the flash and the fade.</item>
    ///         <item>Disassembly: <c>KILL_PLAYER</c> (<c>$30EF</c>).</item>
    ///     </list>
    /// </remarks>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>How many lives the player has left, counting the one being played. Each death takes one off.</summary>
    public int Lives => _livesCounter.Lives;

    /// <summary>
    ///     Which player this is: 1, or 2 in a two-player simultaneous game. Player 2 is drawn with their own, recoloured
    ///     sprites (<see cref="TextureSet.Player2AnimationFrameTextures" />).
    /// </summary>
    public int Number { get; init; } = 1;

    /// <summary>Where the player's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c> (<c>$2FD0</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>How many steps a walk's cycle has before it starts again.</summary>
    internal static int WalkCycleLength => WalkCycle.Length;

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. A dying player plays the death
    ///     animation, and a living player moves, fires and animates.
    /// </summary>
    /// <param name="gameTime">Not used. The player counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     Before the game is live the player does nothing.
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (this.IsDead())
            return;

        // A brain holds the player still and moves them itself.
        if (IsBeingReprogrammed)
            return;

        if (this.IsDying())
        {
            // The Player does not move while the death animation plays.
            AdvanceDeath(playField);
            return;
        }

        // The Player cannot move or fire until the start of the wave is over (ROM: RRG23.ASM PLAYRV).
        if (!playField.IsLive())
            return;

        AdvanceInvincibility();

        var playerInputState = playField.PlayfieldPlayers.GetInputSource(this).Poll();
        var move = playerInputState.MoveDirection;

        // The shoot stick only picks which way the Player fires. It does not change which way the Player faces.
        var aimDirection = Direction8Extensions.CreateFromDelta(playerInputState.ShootDirection);

        FacingDirection = Direction8Extensions.CreateFromDelta(move) ?? FacingDirection;
        MoveOnce(move, playField);
        AdvanceWalkAnimation(move);

        UpdateFiring(playerInputState, aimDirection, playField);
    }

    /// <summary>Draws the walk animation frame. A dying player is drawn as the same shape, filled with one colour.</summary>
    /// <param name="spriteBatch">What the player is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (this.IsDead())
            return;

        // A player a brain holds is drawn as a family member it holds is: a one-colour shape on a one-colour box.
        if (IsBeingReprogrammed)
        {
            _textureSet.BlitterDraw.DrawSpriteSolidWithBackground(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ReprogramTuning.BackgroundPaletteIndex),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ReprogramTuning.ShapePaletteIndex));
            return;
        }

        if (IsHiddenByBlink())
            return;

        // A dying Player is drawn as a shape filled with one colour.
        if (this.IsDying())
        {
            _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(),
                _textureSet.BlitterDraw.GetPaletteIndexColour(GetDeathSolidPaletteIndex()));
            return;
        }

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>Gives the player one more life. This is done when the score passes the number of points that earns one.</summary>
    public void AddLife()
    {
        _livesCounter.AddLife();
        _gameEvents.Raise(new GameEvent(GameEventKind.ExtraLifeAwarded, Position));
    }

    /// <summary>The box the player takes up on the screen.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRF.ASM</c> <c>PLAYER</c>. The arcade checks against the sprite, not against a
    ///             square of a fixed size.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c> (<c>$2FD0</c>).</item>
    ///     </list>
    /// </remarks>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>The walk animation frame the player is showing. A dying player is the same shape, filled with one colour.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return GetAnimationFrames()[GetWalkAnimationFrameIndex()];
    }

    /// <summary>
    ///     Says whether the player cannot be hurt just now, because the countdown in
    ///     <see cref="_invincibilityTicksRemaining" /> is still running.
    /// </summary>
    public bool IsInvincible()
    {
        return _invincibilityTicksRemaining > 0;
    }

    /// <summary>Kills the player, when something deadly touches them. It does nothing if the player is already dying or dead.</summary>
    public void Kill()
    {
        if (InvincibleForTesting)
            return; // The Player cannot be killed while InvincibleForTesting is on.

        if (!this.IsAlive())
            return;

        StartDeath();
    }

    /// <summary>
    ///     Works out which animation frame a walk shows at a step of its cycle, as a place in
    ///     <see cref="TextureSet.PlayerAnimationFrameTextures" />.
    /// </summary>
    /// <param name="walkSequence">The walk.</param>
    /// <param name="walkCycleIndex">The step of the walk's cycle, from 0 to <see cref="WalkCycleLength" /> less 1.</param>
    /// <returns>The place of the animation frame, counting from 0.</returns>
    internal static int GetWalkAnimationFrameIndex(WalkSequence walkSequence, int walkCycleIndex)
    {
        return ((int)walkSequence * 3) + WalkCycle[walkCycleIndex];
    }

    /// <summary>Works out which walk to show for a direction. Walking diagonally shows the left walk or the right walk.</summary>
    /// <param name="direction">The way the player is facing.</param>
    /// <returns>The walk to show.</returns>
    /// <remarks>This is the arcade's own rule.</remarks>
    internal static WalkSequence GetWalkSequence(Direction8 direction)
    {
        return direction switch
        {
            Direction8.Left or Direction8.UpLeft or Direction8.DownLeft => WalkSequence.Left,
            Direction8.Right or Direction8.UpRight or Direction8.DownRight => WalkSequence.Right,
            Direction8.Down => WalkSequence.Down,
            _ => WalkSequence.Up
        };
    }

    /// <summary>
    ///     The player's walk animation frames: player 1's, or player 2's recoloured ones. A prog the player is turned into
    ///     wears them too.
    /// </summary>
    internal IReadOnlyList<Texture2D> GetAnimationFrames()
    {
        return Number == 2 ? _textureSet.Player2AnimationFrameTextures : _textureSet.PlayerAnimationFrameTextures;
    }

    /// <summary>
    ///     The brain has let go: the player became a prog, or was lost when they or the brain were shot. They are dead at
    ///     once, with no death animation. It does nothing unless a brain holds them.
    /// </summary>
    internal void FinishReprogramming()
    {
        if (!IsBeingReprogrammed)
            return;

        IsBeingReprogrammed = false;
        LifeState = EntityLifeState.Dead;
    }

    /// <summary>Finds the first living electrode this player is walking onto. The player and the electrode both die.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>The meeting, or null when the player touches none.</returns>
    internal PlayerHitElectrodeResult? GetElectrodeHit(ElectrodeList electrodes)
    {
        if (electrodes.GetFirstAliveTouching(this, _contactTestStrategy) is not { } electrode)
            return null;

        return new PlayerHitElectrodeResult(electrode, this);
    }

    /// <summary>
    ///     Finds the first deadly thing this player is touching: a walking robot or an enemy shot, looked for kind by kind
    ///     in the arcade's order. Only the player dies; the thing touched is not removed.
    /// </summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>The touch, or null when nothing deadly touches the player.</returns>
    /// <remarks>Which kinds are deadly comes from <see cref="EnemyKindRow.KillsPlayerOnContact" />.</remarks>
    internal PlayerTouchedDeadThingResult? GetDeadlyTouch(PlayfieldEntities playfieldEntities)
    {
        foreach (var enemyKindRow in EnemyKinds.KindsThatKillPlayerOnContact)
            if (playfieldEntities.GetFirstAliveTouching(enemyKindRow.Kind, this, _contactTestStrategy) is { } deadEntity)
                return new PlayerTouchedDeadThingResult(deadEntity, this);

        return null;
    }

    /// <summary>
    ///     Finds every living enemy touching this player while they are protected after a death. Each one dies;
    ///     the player is not harmed.
    /// </summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>One result for each enemy touching, kind by kind in the arcade's order.</returns>
    /// <remarks>
    ///     Port only. Which kinds die comes from <see cref="EnemyKindRow.DiesTouchingInvinciblePlayer" />: every kind apart
    ///     from the hulk and the enemy shots, which pass through a protected player harmlessly.
    /// </remarks>
    internal IEnumerable<EnemyTouchedInvinciblePlayerResult> GetEnemiesTouchingWhileInvincible(PlayfieldEntities playfieldEntities)
    {
        foreach (var enemyKindRow in EnemyKinds.KindsThatDieTouchingInvinciblePlayer)
            foreach (var touched in playfieldEntities.GetAliveTouching(enemyKindRow.Kind, this, _contactTestStrategy))
                yield return new EnemyTouchedInvinciblePlayerResult(touched, enemyKindRow, this);
    }

    /// <summary>
    ///     Works out where a player gets to in one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.
    ///     The player cannot go into the wall or an indestructible electrode.
    /// </summary>
    /// <param name="from">Where the player is before the move.</param>
    /// <param name="move">The way the player moves: left, right or neither, and up, down or neither.</param>
    /// <param name="playField">The playfield, whose wall and indestructible electrodes the player cannot go into.</param>
    /// <returns>Where the player is after the move.</returns>
    internal static IntVector2 GetPositionAfterMove(IntVector2 from, IntVector2 move, PlayField playField)
    {
        // The sideways move is tried first, then the up-or-down move. A move that would put the Player in the wall or an indestructible electrode is not made.
        var candidate = from;
        var dx = move.X * PlayerTuning.PlayerStepPixels;
        if (dx != 0)
            candidate = GetPositionAfterStep(candidate, new IntVector2(dx, 0), playField);

        var dy = move.Y * PlayerTuning.PlayerStepPixels;
        if (dy != 0)
            candidate = GetPositionAfterStep(candidate, new IntVector2(0, dy), playField);

        return candidate;
    }

    /// <summary>The palette index that the dying player is filled with.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PDEATH</c>.</item>
    ///         <item>Disassembly: <c>KILL_PLAYER</c> (<c>$30EF</c>).</item>
    ///     </list>
    ///     It is the white palette index, then a palette index picked at random, then the palette index that fades to black.
    /// </remarks>
    internal int GetDeathSolidPaletteIndex()
    {
        var isFading = _deathStage == PlayerDeathPhase.Fade;
        if (isFading)
            return PlayerTuning.PlayerDeathFadePaletteIndex;

        return _deathFlashPaletteIndex;
    }

    /// <summary>
    ///     Which animation frame is showing, as a place in <see cref="TextureSet.PlayerAnimationFrameTextures" />, counting from
    ///     0.
    /// </summary>
    /// <remarks>The arcade numbers its animation frames from 1 to 12, so the arcade's number is one more than this.</remarks>
    internal int GetWalkAnimationFrameIndex()
    {
        return GetWalkAnimationFrameIndex(_walkSequence, _walkCycleIndex);
    }

    /// <summary>
    ///     Says whether the player is in the hidden part of a blink. A player protected after a death blinks for exactly as
    ///     long as the protection lasts, so a player who has stopped blinking can be killed again.
    /// </summary>
    /// <remarks>Port only.</remarks>
    internal bool IsHiddenByBlink()
    {
        return IsInvincible() && _invincibilityFlickerTicks >= PlayerTuning.InvincibilityFlickerVisibleTicks;
    }

    /// <summary>Says whether the death animation has reached its fade, which takes over a palette index.</summary>
    internal bool IsInDeathFade()
    {
        return this.IsDying() && _deathStage == PlayerDeathPhase.Fade;
    }

    /// <summary>Puts the player at <paramref name="position" />.</summary>
    /// <param name="position">Where to put the player's top-left corner.</param>
    internal void MoveTo(IntVector2 position)
    {
        _position = position;
    }

    /// <summary>
    ///     Protects the player for <see cref="PlayerTuning.PlayerInvincibilityTicks" /> ticks, while they blink, as they
    ///     come back after a death. The ticks only count down once the player can move.
    /// </summary>
    /// <remarks>Port only: only a two-player simultaneous game protects a player, and it does so each time one comes back.</remarks>
    internal void ProtectAfterDeath()
    {
        _invincibilityTicksRemaining = PlayerTuning.PlayerInvincibilityTicks;
        _invincibilityFlickerTicks = 0;
    }

    /// <summary>
    ///     Brings a player who has died back on the field at <paramref name="position" />, facing down and standing still.
    ///     It does nothing unless the player is dead. Whoever brings them back says whether they are protected
    ///     (<see cref="ProtectAfterDeath" />).
    /// </summary>
    /// <param name="position">Where to put the player's top-left corner.</param>
    /// <remarks>Port only: a two-player simultaneous game brings a player back while the other plays on.</remarks>
    internal void Rejoin(IntVector2 position)
    {
        if (!this.IsDead())
            return;

        _position = position;
        LifeState = EntityLifeState.Alive;
        FacingDirection = Direction8.Up;
        _walkSequence = GetWalkSequence(Direction8.Down);
        _walkCycleIndex = 0;
        _walkAnimationCountUp = 1;
        _laserFireTimer.Restart();
        FiredLaserThisUpdate = false;
    }

    /// <summary>Starts the death animation, even when <see cref="InvincibleForTesting" /> is on.</summary>
    internal void StartDeathForTesting()
    {
        if (this.IsAlive())
            StartDeath();
    }

    /// <summary>
    ///     Takes the player off the field for good, without a death: they are dead from the start, so they are not drawn,
    ///     do not move and cannot be hit. A player out of lives in a two-player simultaneous game is put on each new field
    ///     like this.
    /// </summary>
    internal void TakeOutOfPlay()
    {
        LifeState = EntityLifeState.Dead;
    }

    /// <summary>Works out where the top-left corner of a laser starts.</summary>
    /// <param name="direction">The way the laser is fired.</param>
    /// <param name="playfieldBounds">The inside of the wall. Columns are counted from its left edge.</param>
    /// <returns>The place, in port pixels. It is always on a whole column, even when the player is half a column along.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>LTAB</c>, the table of where each shot starts.</item>
    ///         <item>
    ///             Disassembly: the table at <c>$3237</c>, 6 bytes for each direction, of which the third is the columns and
    ///             the fourth is the rows. <c>$3215</c> to <c>$321D</c> adds them to the player's whole column and row.
    ///         </item>
    ///     </list>
    /// </remarks>
    private IntVector2 GetLaserStart(Direction8 direction, Rectangle playfieldBounds)
    {
        (int Columns, int Rows) offset = direction switch
        {
            Direction8.Up => (2, DirectionSigns.Up),
            Direction8.Down => (2, 4),
            Direction8.Left => (0, 4),
            Direction8.Right => (2, 4),
            Direction8.UpLeft => (0, 0),
            Direction8.DownLeft => (0, 4),
            Direction8.UpRight => (2, 0),
            _ => (2, 4) // Down and to the right.
        };
        var playerColumn = ScreenSize.ToWholeColumns(_position.X - playfieldBounds.X);
        return new IntVector2(
            playfieldBounds.X + ScreenSize.ToPortPixelsFromColumns(playerColumn + offset.Columns),
            _position.Y + ScreenSize.ToPortPixelsFromArcadePixels(offset.Rows));
    }

    /// <summary>Makes a move either sideways or up-and-down, unless the wall or an indestructible electrode is in the way.</summary>
    /// <param name="from">Where the player is before the move.</param>
    /// <param name="delta">The move: either sideways or up-and-down, never both.</param>
    /// <param name="playField">The playfield, whose wall and indestructible electrodes the player must not go into.</param>
    /// <returns>Where the player is after the move, or <paramref name="from" /> when something is in the way.</returns>
    private static IntVector2 GetPositionAfterStep(IntVector2 from, IntVector2 delta, PlayField playField)
    {
        var stepped = from + delta;
        Rectangle bounds = new(from.X, from.Y, CollisionSize.Width, CollisionSize.Height);
        var steppedBounds = bounds with { X = stepped.X, Y = stepped.Y };
        var isFree = WallLimits.IsInsideWall(playField.PlayfieldWall.PlayfieldBounds, steppedBounds) &&
                     !playField.PlayfieldEntities.IndestructibleElectrodes.IsInTheWay(bounds, steppedBounds);
        return isFree ? stepped : from;
    }

    /// <summary>Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see> of the death animation: the flashes, then the fade.</summary>
    /// <param name="playField">The playfield, whose palette is used for the fade.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRX7.ASM</c> the death routine.</item>
    ///         <item>Disassembly: <c>KILL_PLAYER</c> (<c>$30EF</c>).</item>
    ///     </list>
    ///     The fade takes over one palette index. That palette index's own colour changes are stopped while the fade runs,
    ///     and are started again when it is over.
    /// </remarks>
    private void AdvanceDeath(PlayField playField)
    {
        var intervalArcadeFrames = GetDeathPhaseArcadeFrames();
        if (!_deathArcadeFrameTimer.Tick(intervalArcadeFrames))
            return;

        switch (_deathStage)
        {
            case PlayerDeathPhase.White:
                EndWhiteDeathFlash(playField);
                break;

            case PlayerDeathPhase.Colour:
                BeginWhiteDeathFlash();
                break;

            default:
                AdvanceDeathFade(playField);
                break;
        }
    }

    /// <summary>Gets how long the phase of the death animation that is showing lasts, in arcade frames. For the fade it is each colour's time.</summary>
    private int GetDeathPhaseArcadeFrames()
    {
        return _deathStage switch
        {
            PlayerDeathPhase.White => PlayerTuning.PlayerDeathWhiteArcadeFrames,
            PlayerDeathPhase.Colour => PlayerTuning.PlayerDeathColourArcadeFrames,
            _ => PlayerTuning.PlayerDeathFadeArcadeFrames
        };
    }

    /// <summary>Ends a white flash: a coloured flash comes next, or the fade after the last one.</summary>
    /// <param name="playField">The playfield, whose palette is used for the fade.</param>
    /// <remarks>
    ///     The last white flash has no coloured flash after it. Original source: <c>RRX7.ASM</c> <c>PDTH1</c>,
    ///     <c>DEC PD,U / BEQ PDTH2</c>.
    /// </remarks>
    private void EndWhiteDeathFlash(PlayField playField)
    {
        if (--_deathFlashIterationsRemaining <= 0)
        {
            BeginDeathFade(playField);
            return;
        }

        BeginColouredDeathFlash();
    }

    /// <summary>Begins a coloured flash, in a palette index picked at random.</summary>
    private void BeginColouredDeathFlash()
    {
        var pick = _random.Next(PlayerTuning.PlayerDeathFlashPaletteIndices.Count);
        _deathFlashPaletteIndex = PlayerTuning.PlayerDeathFlashPaletteIndices[pick];
        _deathStage = PlayerDeathPhase.Colour;
    }

    /// <summary>Begins a white flash.</summary>
    private void BeginWhiteDeathFlash()
    {
        _deathFlashPaletteIndex = PlayerTuning.PlayerDeathWhitePaletteIndex;
        _deathStage = PlayerDeathPhase.White;
    }

    /// <summary>Shows the next colour of the fade. The last colour is black, and after it the player is dead.</summary>
    /// <param name="playField">The playfield, whose palette is used for the fade.</param>
    private void AdvanceDeathFade(PlayField playField)
    {
        _deathFadeIndex++;
        WriteDeathFade(playField);
        if (_deathFadeIndex < PlayerTuning.PlayerDeathFadeValues.Count - 1)
            return;

        EndDeathFade(playField);
        LifeState = EntityLifeState.Dead;
    }

    /// <summary>Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see> of the countdown for the time the player cannot be hurt, and of its flicker.</summary>
    private void AdvanceInvincibility()
    {
        if (_invincibilityTicksRemaining > 0)
            _invincibilityTicksRemaining--;

        _invincibilityFlickerTicks =
            (_invincibilityFlickerTicks + 1) % (PlayerTuning.InvincibilityFlickerVisibleTicks +
                                              PlayerTuning.InvincibilityFlickerHiddenTicks);
    }

    /// <summary>
    ///     Moves the walk animation on by one arcade frame. When the move stick is not being pushed, the animation frame
    ///     stays as it is and the count stops.
    /// </summary>
    /// <param name="move">The way the move stick is pushed: left, right or neither, and up, down or neither.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>PLAYER</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>MOVE_PLAYER</c>, <c>$2FFC</c> to <c>$302E</c>.</item>
    ///     </list>
    /// </remarks>
    private void AdvanceWalkAnimation(IntVector2 move)
    {
        if (move == IntVector2.Zero)
            return;

        var walkSequence = GetWalkSequence(FacingDirection);
        if (walkSequence != _walkSequence)
        {
            // The Player has turned, so the walk starts again from its first animation frame, shown at once.
            _walkSequence = walkSequence;
            _walkCycleIndex = 0;
            _walkAnimationCountUp = 1;
            return;
        }

        if (_walkAnimationCountUp == 0)
            _walkCycleIndex = (_walkCycleIndex + 1) % WalkCycle.Length;

        _walkAnimationCountUp = (_walkAnimationCountUp + 1) % WalkAnimationIntervalTicks;
    }

    /// <summary>
    ///     Starts the fade. It stops the fade palette index's own colour changes, and sets the palette index to the first colour of the
    ///     fade.
    /// </summary>
    /// <param name="playField">The playfield, whose palette is used for the fade.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRX7.ASM</c>, the death routine. The routines that change the palette's colours are
    ///             in RRS22.ASM.
    ///         </item>
    ///         <item>Disassembly: <c>KILL_PLAYER</c> (<c>$30EF</c>).</item>
    ///     </list>
    ///     The other colour changes carry on as normal. Only the fade palette index's own changes are stopped.
    /// </remarks>
    private void BeginDeathFade(PlayField playField)
    {
        _deathStage = PlayerDeathPhase.Fade;
        _deathFadeIndex = 0;
        playField.GamePalette?.SuspendPaletteIndex(PlayerTuning.PlayerDeathFadePaletteIndex);
        WriteDeathFade(playField);
    }

    /// <summary>
    ///     Ends the death fade. The fade's palette index gets its own colour changes back, unless another player's fade is
    ///     still using it.
    /// </summary>
    /// <param name="playField">The playfield, which holds the palette and the other player.</param>
    private void EndDeathFade(PlayField playField)
    {
        if (!playField.Players.HasAnotherInDeathFade(this))
            playField.GamePalette?.ResumePaletteIndex(PlayerTuning.PlayerDeathFadePaletteIndex);
    }

    /// <summary>
    ///     Moves the player the way the move stick is pushed, for one
    ///     <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. The player cannot go into the wall or an indestructible electrode.
    /// </summary>
    /// <param name="move">The way the move stick is pushed: left, right or neither, and up, down or neither.</param>
    /// <param name="playField">The playfield, whose wall and indestructible electrodes the player cannot go into.</param>
    private void MoveOnce(IntVector2 move, PlayField playField)
    {
        var candidate = GetPositionAfterMove(_position, move, playField);
        MovingDirection = Direction8Extensions.CreateFromDelta(candidate - _position);
        _position = candidate;
    }

    /// <summary>Puts the death animation back at its first white flash.</summary>
    private void ResetDeathAnimation()
    {
        _deathStage = PlayerDeathPhase.White;
        _deathArcadeFrameTimer.Restart();
        _deathFlashIterationsRemaining = PlayerTuning.PlayerDeathFlashIterations;
        _deathFlashPaletteIndex = PlayerTuning.PlayerDeathWhitePaletteIndex;
        _deathFadeIndex = 0;
    }

    /// <summary>
    ///     Starts the player dying and takes off a life. <see cref="Kill" /> and <see cref="StartDeathForTesting" /> both
    ///     use it.
    /// </summary>
    private void StartDeath()
    {
        LifeState = EntityLifeState.Dying;
        ResetDeathAnimation();
        _livesCounter.LoseLife();
        _gameEvents.Raise(new GameEvent(GameEventKind.PlayerKilled, Position));
    }

    /// <summary>Fires a laser when the fire control is held. The first comes two arcade frames after the press.</summary>
    /// <param name="playerInputState">The controls as they are on this <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</param>
    /// <param name="aimDirection">The way the shoot stick is pushed, or null when it is not pushed.</param>
    /// <param name="playField">The playfield, which holds the lasers.</param>
    /// <remarks>
    ///     Holding it down keeps firing, as often as <see cref="LaserFireTimer" /> says. When the player already has as many
    ///     lasers in flight as are allowed, the shot waits until one of them has gone.
    /// </remarks>
    private void UpdateFiring(PlayerInputState playerInputState, Direction8? aimDirection, PlayField playField)
    {
        FiredLaserThisUpdate = false;
        var fireDirection = aimDirection ?? FacingDirection;
        if (!_laserFireTimer.Tick(playerInputState.FireHeld ? fireDirection : null))
            return;

        var laserStart = GetLaserStart(fireDirection, playField.GetPlayfieldBounds());
        FiredLaserThisUpdate = playField.PlayfieldPlayers.TryFireLaser(this, laserStart, fireDirection);
        if (!FiredLaserThisUpdate)
            _laserFireTimer.TryAgainOnNextArcadeFrame();
    }

    /// <summary>Sets the fade palette index to the next colour of the fade.</summary>
    /// <param name="playField">The playfield, whose palette holds the fade palette index.</param>
    private void WriteDeathFade(PlayField playField)
    {
        playField.GamePalette?.SetPaletteIndexValue(PlayerTuning.PlayerDeathFadePaletteIndex, PlayerTuning.PlayerDeathFadeValues[_deathFadeIndex]);
    }

    /// <inheritdoc />
    void IBrainVictim.BeginReprogramming()
    {
        BeginReprogramming();
    }

    /// <inheritdoc />
    /// <remarks>The prog wears the player's look and goes for the other player.</remarks>
    Prog IBrainVictim.CreateProg(EntityParams entityParams)
    {
        return new Prog(entityParams, Position, this);
    }

    /// <inheritdoc />
    void IBrainVictim.FinishReprogramming()
    {
        FinishReprogramming();
    }

    /// <inheritdoc />
    void IBrainVictim.MoveTo(IntVector2 position)
    {
        MoveTo(position);
    }

    /// <summary>
    ///     A brain has caught the player (port only, notes §158). Whatever happens next, the player is lost: they lose a
    ///     life now, and stop, held, until the brain lets go. It does nothing unless the player is alive.
    /// </summary>
    private void BeginReprogramming()
    {
        if (!this.IsAlive())
            return;

        IsBeingReprogrammed = true;
        LifeState = EntityLifeState.Dying;
        ResetDeathAnimation();
        _livesCounter.LoseLife();
        _gameEvents.Raise(new GameEvent(GameEventKind.PlayerKilled, Position));
    }
}
