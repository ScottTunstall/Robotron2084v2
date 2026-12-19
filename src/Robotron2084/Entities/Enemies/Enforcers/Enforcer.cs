using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Enforcers;

/// <summary>
///     An enforcer is a small, fast robot dropped by spheroids. It grows in place for a moment, then flies around
///     firing sparks at you.
/// </summary>
/// <seealso cref="Spheroid" />
/// <seealso cref="Spark" />
/// <remarks>
///     It acts on a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     It also moves steadily, timed by <see cref="_moveArcadeFrameTimer" />, and <see cref="_growArcadeFrameTimer" /> times its growing.
///     Its shots have a slower <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> of their own, counted by <see cref="_ticksToFireBeat" />.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRC11.ASM</c>, routine <c>ENFR1</c> (with <c>ENFNV</c>, <c>ENFDRP</c>
///             sub-blocks)
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_AI</c> (<c>$139D</c>). The enforcer is made in
///             <c>DROP_ENFORCER</c>/<c>CREATE_ENFORCER</c>
///         </item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Enforcer" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Enforcer : IEntity, IExplodable, IRemovable, IRunsOff
{
    /// <summary>
    ///     How much slower the enforcer goes than the gap to the spot it is heading for. The bigger this is, the slower it
    ///     goes.
    /// </summary>
    private const int ApproachDivisor = 2;

    /// <summary>
    ///     The enforcer heads for a random spot in an area below and to the right of the player. This is how many columns
    ///     wide that area is.
    /// </summary>
    /// <remarks>ROM: <c>ENFR1</c>.</remarks>
    private const int DestinationZoneColumns = 32;

    /// <summary>How many rows tall the area the enforcer heads for is (see <see cref="DestinationZoneColumns" />).</summary>
    /// <remarks>ROM: <c>ENFR1</c>.</remarks>
    private const int DestinationZoneRows = 32;

    /// <summary>
    ///     One more than the most <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> the enforcer waits before it
    ///     picks a new spot to head for. The fewest is 0.
    /// </summary>
    /// <remarks>ROM: <c>ENFR1</c>.</remarks>
    private const int NewDestinationBeatsMaxExclusive = 32;

    /// <summary>
    ///     How big the enforcer is, in port pixels. It is the size of the enforcer's sprite.
    /// </summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Height));

    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();

    private readonly int _fireIntervalBeats;
    private readonly IGameEvents _gameEvents;
    private readonly ArcadeFrameTimer _growArcadeFrameTimer = new();

    /// <summary>Times the enforcer's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private int _fireBeatsRemaining;

    /// <summary>Which of the growing animation frames is showing, counting from 0.</summary>
    private int _growStep;

    private int _newDestinationBeatsRemaining;

    /// <summary>How many ticks are left until the next of the beats that the wait between sparks is counted in.</summary>
    private int _ticksToFireBeat = EnforcerTuning.FireBeatIntervalTicks;
    private IntVector2 _position;

    /// <summary>How the enforcer runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;
    private IntVector2 _remainderSubpixels;

    /// <summary>
    ///     How far the enforcer goes on each move, sideways and up or down, in 256ths of a pixel. It moves steadily,
    ///     separately from its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
    /// </summary>
    private IntVector2 _velocitySubpixels;

    /// <summary>Makes an enforcer. It cannot move until it has grown.</summary>
    /// <param name="entityParams">
    ///     What the enforcer shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick where it heads for and how long it waits between shots.
    /// </param>
    /// <param name="position">Where the enforcer's top-left corner is.</param>
    /// <param name="fireIntervalBeats">
    ///     The most fire beats (<see cref="EnforcerTuning.FireBeatIntervalTicks" />) this wave's enforcer waits between
    ///     shots. Each wait is a random number of them from 1 up to this.
    /// </param>
    /// <remarks>ROM: <c>ENSTIM</c>.</remarks>
    public Enforcer(
        EntityParams entityParams,
        IntVector2 position,
        int fireIntervalBeats)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _random = entityParams.Random;
        _fireIntervalBeats = fireIntervalBeats;
        // The enforcer picks where to go on its first beat. Its first shot comes after a random number of fire beats.
        _newDestinationBeatsRemaining = 0;
        _fireBeatsRemaining = ArcadeRandom.PickUpTo(entityParams.Random, _fireIntervalBeats);
    }

    /// <summary>Alive until it is killed. It is never Dying, because it has no death animation.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the enforcer's top-left corner is.</summary>
    /// <remarks>The ROM's OBJX/OBJY.</remarks>
    public IntVector2 Position => _position;

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. The enforcer grows, then it moves. On a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> it picks where to head for, and on a fire beat it fires a spark,
    ///     if it is time to.
    /// </summary>
    /// <param name="gameTime">Not used. The enforcer counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        if (playField.RobotsFrozen())
            return;

        // A growing enforcer cannot move or shoot. It may finish growing on this tick, and then it moves at once.
        if (IsGrowing() && _growArcadeFrameTimer.Tick(EnforcerTuning.GrowIntervalArcadeFrames))
            TakeGrowStep();
        if (IsGrowing())
            return;

        if (_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce(playField);
        if (_beatArcadeFrameTimer.Tick(EnforcerTuning.BeatIntervalArcadeFrames))
            ActOnBeat(playField);
        if (--_ticksToFireBeat <= 0)
        {
            _ticksToFireBeat = EnforcerTuning.FireBeatIntervalTicks;
            FireIfDue(playField);
        }
    }

    /// <summary>Draws the enforcer: a growing animation frame while it grows, and the full-size one after that.</summary>
    /// <param name="spriteBatch">What the enforcer is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the enforcer takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>
    ///     The animation frame the enforcer is showing: one of the growing ones while it grows, and the full-size one
    ///     after that.
    /// </summary>
    /// <remarks>
    ///     The growing animation frames are the ROM's <c>ENGD1</c> to <c>ENGD5</c>. They are the second to the sixth in
    ///     the set.
    /// </remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        if (!this.IsAlive() || !IsGrowing())
            return _textureSet.EnforcerTexture;

        var frame = Math.Clamp(GetGrowAnimationFrameIndex(), 0, _textureSet.EnforcerAnimationFrameTextures.Length - 2);
        return _textureSet.EnforcerAnimationFrameTextures[1 + frame];
    }

    /// <inheritdoc />
    /// <remarks>It is the animation frame showing now (<see cref="GetCurrentAnimationFrameTexture" />).</remarks>
    public Texture2D GetExplosionAnimationFrameTexture()
    {
        return GetCurrentAnimationFrameTexture();
    }

    /// <inheritdoc />
    /// <remarks>It is the same box as <see cref="GetBounds" />.</remarks>
    public Rectangle GetExplosionBounds()
    {
        return GetBounds();
    }

    /// <summary>Kills the enforcer at once. It has no death animation.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c>, routine <c>ENFKIL</c></item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_COLLISION_HANDLER</c> (<c>$1483</c>)</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Enforcer));
    }

    /// <inheritdoc />
    /// <remarks>A enforcer has no way to face, so it only stands still.</remarks>
    public void Face(Direction8 way)
    {
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It has no walk, so it only moves.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
    }

    /// <summary>Which of the growing animation frames is showing, counting from 0, or -1 once the enforcer has grown.</summary>
    internal int GetGrowAnimationFrameIndex()
    {
        return IsGrowing() ? _growStep : -1;
    }

    /// <summary>Picks at random how many <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> the enforcer waits before it picks a new spot to head for.</summary>
    private static int GetRandomNewDestinationBeats(Random random)
    {
        return random.Next(0, NewDestinationBeatsMaxExclusive);
    }

    /// <summary>
    ///     What the enforcer does on its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. It counts down to
    ///     picking a new spot to head for.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c>, routine <c>ENFR1</c></item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_AI</c> (<c>$139D</c>)</item>
    ///     </list>
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        if (--_newDestinationBeatsRemaining <= 0)
        {
            _newDestinationBeatsRemaining = GetRandomNewDestinationBeats(_random);
            SetRandomVelocity(playField);
        }
    }

    /// <summary>
    ///     Counts down one fire beat towards the next shot. When the count runs out, the enforcer fires a spark, if there is
    ///     room for another on the screen.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c>, routines <c>ENFR1A</c> and <c>ENFSHT</c>. The arcade counts down on the
    ///             enforcer's ordinary beat; the port's slower one is not the arcade's (notes §164).
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$13A6</c> and <c>CREATE_SPARK</c> (<c>$1404</c>)</item>
    ///     </list>
    /// </remarks>
    private void FireIfDue(PlayField playField)
    {
        if (--_fireBeatsRemaining > 0)
            return;

        _fireBeatsRemaining = GetRandomFireBeats(_random);
        if (playField.MidWaveSpawners.SparkSpawner.CanSpawn())
            // The spark is aimed at the place where the Player is now.
            playField.MidWaveSpawners.SparkSpawner.Spawn(_position, playField.PlayfieldPlayers.GetNearestPlayerPosition(_position));
    }

    /// <summary>
    ///     Picks at random how many fire beats the enforcer waits before its next shot. The pick is the arcade's own (see
    ///     <see cref="ArcadeRandom" />), which gives longer waits more often than an even spread would.
    /// </summary>
    private int GetRandomFireBeats(Random random)
    {
        return ArcadeRandom.PickUpTo(random, _fireIntervalBeats);
    }

    /// <summary>True while the enforcer is still growing, when it must not move or shoot.</summary>
    private bool IsGrowing()
    {
        return _growStep < EnforcerTuning.GrowSteps;
    }

    /// <summary>
    ///     Makes one move. The sideways part of the move is made only if it keeps the enforcer inside the playfield, and
    ///     the same goes for the up-and-down part.
    /// </summary>
    /// <param name="playField">The playfield, whose walls the enforcer stays inside.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRS22.ASM</c>, routine <c>OPB80</c>, which moves every moving object</item>
    ///         <item>
    ///             Disassembly: <c>asm/robomame.asm</c> at
    ///             <c>MOVE_ALL_SPHEROIDS_ENFORCERS_SPARKS_AND_DRAW_IF_ABOVE_RASTER_BEAM</c> (<c>$DCFF</c>), and its twin
    ///             for the lower half of the screen,
    ///             <c>MOVE_ALL_SPHEROIDS_ENFORCERS_SPARKS_AND_DRAW_IF_BELOW_RASTER_BEAM</c> (<c>$DD90</c>)
    ///         </item>
    ///     </list>
    /// </remarks>
    private void MoveOnce(PlayField playField)
    {
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        _remainderSubpixels += _velocitySubpixels;
        var stepX = _remainderSubpixels.X / ScreenSize.SubpixelsPerPixel;
        var stepY = _remainderSubpixels.Y / ScreenSize.SubpixelsPerPixel;
        _remainderSubpixels -=
            new IntVector2(stepX * ScreenSize.SubpixelsPerPixel, stepY * ScreenSize.SubpixelsPerPixel);

        var x = _position.X + stepX;
        if (stepX != 0 && x >= bounds.X && x + CollisionSize.Width <= bounds.Right)
            _position = _position with { X = x };

        var y = _position.Y + stepY;
        if (stepY != 0 && y >= bounds.Y && y + CollisionSize.Height <= bounds.Bottom)
            _position = _position with { Y = y };
    }

    /// <summary>
    ///     Picks the next spot to head for, which is a random distance below and to the right of the player, and sets the
    ///     enforcer's speed to get there.
    /// </summary>
    /// <param name="playField">The playfield. It says where the player is, and its walls limit where the spot can be.</param>
    private void SetRandomVelocity(PlayField playField)
    {
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var playerPosition = playField.PlayfieldPlayers.GetNearestPlayerPosition(_position);
        var targetX = playerPosition.X + ScreenSize.ToPortPixelsFromColumns(_random.Next(0, DestinationZoneColumns));
        var targetY = playerPosition.Y +
                      ScreenSize.ToPortPixelsFromArcadePixels(_random.Next(0, DestinationZoneRows));
        targetX = Math.Clamp(targetX, bounds.X, bounds.Right - CollisionSize.Width);
        targetY = Math.Clamp(targetY, bounds.Y, bounds.Bottom - CollisionSize.Height);

        IntVector2 delta = new(targetX - _position.X, targetY - _position.Y);

        // The further the enforcer is from the spot it is heading for, the faster it goes.
        _velocitySubpixels = new IntVector2(delta.X / ApproachDivisor, delta.Y / ApproachDivisor);
    }

    /// <summary>Shows the next growing animation frame.</summary>
    /// <remarks>ROM: <c>ENFR0</c> and <c>ENFRCE</c>.</remarks>
    private void TakeGrowStep()
    {
        _growStep++;
    }
}
