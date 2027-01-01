using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Missiles.CruiseMissiles;

/// <summary>
///     A slow, wobbly missile fired by a brain robot. It chases the player and bounces off walls, leaving a trail
///     behind it.
/// </summary>
/// <seealso cref="Brain" />
/// <seealso cref="PlayerLaser" />
/// <remarks>
///     It acts on a <see cref="ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRB10.ASM</c>, routine <c>CMISL</c> (fired via <c>BRNSHT</c>, steered by
///             <c>GCMDIR</c>, moved by <c>CMMOV</c>)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$2006</c> (<c>CREATE_CRUISE_MISSILE</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.CruiseMissile" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class CruiseMissile : IEntity, IRemovable
{
    /// <summary>How long one <see cref="ArcadeFrameTimer">beat</see> lasts.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>CMISL</c>, <c>NAP 2</c>. Disassembly: <c>LDA #$02</c> at <c>$20BF</c>.</remarks>
    private const int BeatIntervalArcadeFrames = 2;

    /// <summary>
    ///     How far to the left of the player, in columns, or above the player, in rows, the spot the missile heads for can be
    ///     moved.
    /// </summary>
    /// <remarks>Disassembly: <c>$2086</c> and <c>$209B</c>, <c>ADDA #$FA</c>.</remarks>
    private const int DirectionNoiseBase = 6;

    /// <summary>How wide the range is that the spot can be moved across, in columns sideways and in rows up and down.</summary>
    /// <remarks>Disassembly: <c>$2084</c> and <c>$2099</c>, <c>ANDA #$0F</c>.</remarks>
    private const int DirectionNoiseRange = 16;

    /// <summary>How far the missile's left side stays from the right wall, in columns.</summary>
    /// <remarks>Disassembly: <c>$20D5</c>, <c>CMPA #$8E</c>, where the wall is drawn at <c>$90</c>.</remarks>
    private const int ColumnsFromRightWallMin = 0x90 - 0x8E;

    /// <summary>How many moves the missile makes on each <see cref="ArcadeFrameTimer">beat</see>.</summary>
    private const int MovesPerBeat = 2;

    /// <summary>
    ///     The most <see cref="ArcadeFrameTimer">beats</see> a missile may go before it picks a new direction.
    /// </summary>
    private const int NewDirectionMaxBeats = 7;

    /// <summary>
    ///     How big the missile's box is, in port pixels. The box sits up and to the left of the missile's own position.
    /// </summary>
    /// <remarks>
    ///     The disassembly calls this box "FAT PHONY GUY". It is much bigger than the dot the missile is drawn as, which is
    ///     <see cref="CruiseMissileTuning.MarkArcadeWidth" /> by <see cref="CruiseMissileTuning.MarkArcadeHeight" /> arcade
    ///     pixels.
    /// </remarks>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.CruiseMissileCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.CruiseMissileCollisionSize.Height));

    /// <summary>How far the missile goes left or right on each move, in port pixels. It is one column.</summary>
    /// <remarks>The arcade moves it one column on each move. A column is 2 arcade pixels wide.</remarks>
    private static readonly int StepXPortPixels = ScreenSize.ToPortPixelsFromColumns(1);

    /// <summary>How far the missile goes up or down on each move, in port pixels. It is one row.</summary>
    private static readonly int StepYPortPixels = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>Times the missile's beats. The first is due at once.</summary>
    /// <remarks>Disassembly: <c>$D26F</c>, <c>LDA #$01</c>, the delay every new task starts with.</remarks>
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = ArcadeFrameTimer.CreateDue(BeatIntervalArcadeFrames);

    private readonly IGameEvents _gameEvents;
    private readonly Random _random;
    private readonly TextureSet _textureSet;

    /// <summary>
    ///     The places the missile has just been, oldest first. There are never more than
    ///     <see cref="CruiseMissileTuning.TrailMarks" />.
    /// </summary>
    private readonly List<IntVector2> _trail = [];

    private int _newDirectionBeatsRemaining;
    private IntVector2 _position;
    private IntVector2 _velocity; // How many pixels the missile goes left or right, and how many up or down, each time it moves.

    /// <summary>Makes a missile and sends it towards the player.</summary>
    /// <param name="entityParams">
    ///     What the missile shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick which way it goes, and how long it goes before it picks a new direction.
    /// </param>
    /// <param name="origin">Where it appears.</param>
    /// <param name="playerPosition">Where the player is, which the missile heads for first.</param>
    /// <remarks>ROM: it starts 3 columns to the right of the brain's top-left corner and 4 rows below it.</remarks>
    public CruiseMissile(
        EntityParams entityParams,
        IntVector2 origin,
        IntVector2 playerPosition)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = origin;
        _random = entityParams.Random;
        _velocity = GetRandomDirection(playerPosition);
        _newDirectionBeatsRemaining = ArcadeRandom.PickUpTo(_random, NewDirectionMaxBeats);
    }

    /// <summary>Alive until something hits it. It does not run out of time by itself.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the missile is. Its box is worked out from this (see <see cref="GetBounds" />).</summary>
    public IntVector2 Position => _position;

    /// <summary>Gets a copy of the places the missile has just been, oldest first (test hook).</summary>
    internal IReadOnlyList<IntVector2> GetTrail()
    {
        return [.. _trail];
    }

    /// <summary>How many pixels the missile goes left or right, and how many up or down, each time it moves.</summary>
    internal IntVector2 Velocity => _velocity;

    /// <summary>Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. On a <see cref="ArcadeFrameTimer">beat</see>, the missile turns towards the player again if it is time to, and then moves.</summary>
    /// <param name="gameTime">Not used. The missile counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        if (_beatArcadeFrameTimer.Tick(BeatIntervalArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>Draws the trail marks and the missile's head.</summary>
    /// <param name="spriteBatch">What the missile is drawn with.</param>
    /// <remarks>
    ///     Each mark is <see cref="CruiseMissileTuning.MarkArcadeWidth" /> by
    ///     <see cref="CruiseMissileTuning.MarkArcadeHeight" /> arcade pixels, as it was on the arcade screen.
    ///     The trail is drawn in one palette index and the head in another.
    /// </remarks>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        var markWidth = ScreenSize.ToPortPixelsFromArcadePixels(CruiseMissileTuning.MarkArcadeWidth);
        var markHeight = ScreenSize.ToPortPixelsFromArcadePixels(CruiseMissileTuning.MarkArcadeHeight);

        var trailColour = _textureSet.BlitterDraw.GetPaletteIndexColour(CruiseMissileTuning.TrailPaletteIndex);
        foreach (var mark in _trail)
            _textureSet.BlitterDraw.DrawSolidRectangle(spriteBatch, new Rectangle(mark.X, mark.Y, markWidth, markHeight),
                trailColour);

        // The missile's head is drawn as a plain dot, as in the arcade. The arcade's missile sprite is only used for its size, to tell when the missile hits something.
        _textureSet.BlitterDraw.DrawSolidRectangle(
            spriteBatch,
            new Rectangle(_position.X, _position.Y, markWidth, markHeight),
            _textureSet.BlitterDraw.GetPaletteIndexColour(CruiseMissileTuning.HeadPaletteIndex));
    }

    /// <summary>
    ///     The box the missile takes up on the screen. It starts a little up and to the left of the missile's own
    ///     position.
    /// </summary>
    /// <remarks>ROM: the "FAT PHONY GUY" box, which sits up and to the left of the missile's own position.</remarks>
    public Rectangle GetBounds()
    {
        return new Rectangle(
            _position.X + ScreenSize.ToPortPixelsFromColumns(CollisionSizes.CruiseMissileBoxOffsetColumns),
            _position.Y + ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.CruiseMissileBoxOffsetRows),
            CollisionSize.Width,
            CollisionSize.Height);
    }

    /// <summary>Kills the missile at once. Its trail goes with it.</summary>
    /// <remarks>ROM: <c>CMKIL</c>. Nothing is left behind.</remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.CruiseMissile));
        _trail.Clear();
    }

    /// <summary>
    ///     What the missile does on its <see cref="ArcadeFrameTimer">beat</see>. It first turns towards
    ///     the player again, if it is time to, and then moves.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c>, routine <c>CMISL</c></item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>ANIMATE_CRUISE_MISSILE</c> (<c>$20B0</c>)</item>
    ///     </list>
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        if (--_newDirectionBeatsRemaining <= 0)
        {
            _velocity = GetRandomDirection(playField.PlayfieldPlayers.GetNearestPlayerPosition(_position));
            _newDirectionBeatsRemaining = ArcadeRandom.PickUpTo(_random, NewDirectionMaxBeats);
        }

        for (var move = 0; move < MovesPerBeat; move++)
            MoveOnce(playField);
    }

    /// <summary>
    ///     Picks at random which way the missile goes until it next picks a new direction: up or down only, sideways only, or diagonally.
    ///     Whichever it is, it goes towards the player.
    /// </summary>
    /// <param name="playerPosition">Where the player is.</param>
    /// <returns>How far the missile goes on each move, sideways and up or down. A zero means it does not go that way.</returns>
    /// <remarks>
    ///     Half the time it goes up or down only. A quarter of the time it goes sideways only, and a quarter of the time
    ///     diagonally (ROM: <c>GCMDIR</c>).
    /// </remarks>
    private IntVector2 GetRandomDirection(IntVector2 playerPosition)
    {
        var playerColumn = ScreenSize.ToWholeColumns(playerPosition.X);
        var playerRow = ScreenSize.ToWholeRows(playerPosition.Y);
        var column = ScreenSize.ToWholeColumns(_position.X);
        var row = ScreenSize.ToWholeRows(_position.Y);
        if (_random.Next(2) != 0)
            return new IntVector2(0, GetRandomDirectionSign(playerRow, row) * StepYPortPixels);

        var dx = GetRandomDirectionSign(playerColumn, column) * StepXPortPixels;
        var dy = 0;
        var isMovingDiagonally = _random.Next(2) == 0;
        if (isMovingDiagonally)
            dy = GetRandomDirectionSign(playerRow, row) * StepYPortPixels;

        return new IntVector2(dx, dy);
    }

    /// <summary>
    ///     Works out which way to go to get nearer the player, either sideways or up-and-down. The spot it heads for is
    ///     moved a little at random.
    /// </summary>
    /// <param name="target">Where the player is, in columns sideways or in rows up and down.</param>
    /// <param name="mine">Where the missile is, measured the same way.</param>
    /// <returns>1 to go right or down, or -1 to go left or up.</returns>
    private int GetRandomDirectionSign(int target, int mine)
    {
        var noisyTargetCoordinate = target + _random.Next(DirectionNoiseRange) - DirectionNoiseBase;
        return noisyTargetCoordinate >= mine ? 1 : -1;
    }

    /// <summary>Makes one move, bouncing off the walls, and leaves a trail mark where the missile was.</summary>
    /// <param name="playField">The playfield, whose walls the missile bounces off.</param>
    /// <remarks>
    ///     ROM: <c>CMMOV</c>. Sideways and up-and-down bounce separately. A move that would cross a wall is
    ///     turned round and made the other way. The bounce is worked out from the missile's own position, not from
    ///     its bigger box.
    /// </remarks>
    private void MoveOnce(PlayField playField)
    {
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var positionBeforeMove = _position;
        MoveSideways(bounds);
        MoveUpOrDown(bounds);
        LeaveMark(positionBeforeMove);
    }

    /// <summary>Moves the missile left or right, and turns it round at a wall.</summary>
    /// <param name="bounds">The inside of the wall.</param>
    private void MoveSideways(Rectangle bounds)
    {
        if (_velocity.X == 0)
            return;

        var x = _position.X + _velocity.X;
        var lastX = bounds.Right - ScreenSize.ToPortPixelsFromColumns(ColumnsFromRightWallMin);
        if (x < bounds.X || x > lastX)
        {
            _velocity = _velocity with { X = -_velocity.X };
            x = _position.X + _velocity.X;
        }

        _position = _position with { X = Math.Clamp(x, bounds.X, lastX) };
    }

    /// <summary>Moves the missile up or down, and turns it round at a wall.</summary>
    /// <param name="bounds">The inside of the wall.</param>
    private void MoveUpOrDown(Rectangle bounds)
    {
        if (_velocity.Y == 0)
            return;

        var y = _position.Y + _velocity.Y;
        var lastY = bounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(1);
        if (y < bounds.Y || y > lastY)
        {
            _velocity = _velocity with { Y = -_velocity.Y };
            y = _position.Y + _velocity.Y;
        }

        _position = _position with { Y = Math.Clamp(y, bounds.Y, lastY) };
    }

    /// <summary>Leaves a mark where the missile just was. When there are too many marks, the oldest one is taken away.</summary>
    /// <param name="position">Where the missile was.</param>
    private void LeaveMark(IntVector2 position)
    {
        _trail.Add(position);
        if (_trail.Count > CruiseMissileTuning.TrailMarks)
            _trail.RemoveAt(0);
    }
}
