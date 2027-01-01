using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Spheroids;

/// <summary>
///     A spheroid is a drifting ring that floats around dropping little enforcer robots, then flies off the edge of
///     the screen.
/// </summary>
/// <seealso cref="Enforcer" />
/// <remarks>
///     It acts on a <see cref="ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     It also moves steadily, timed by <see cref="_moveArcadeFrameTimer" />.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRC11.ASM</c>, routine <c>CIRCLE</c> (with
///             <c>CIRNAC</c>/<c>CIRGO</c>/<c>CIRC2L</c>/<c>CIRC3L</c>)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$11AF</c> (<c>ANIMATE_SPHEROID</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Spheroid" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Spheroid : IEntity, IAnimationFrameSource, ICollisionMaskSource, IRemovable, IRunsOff
{
    /// <summary>
    ///     The animation frame that a laser is tested against, counting from 0, whatever frame the spheroid is showing: the
    ///     biggest ring of its spin.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRP4</c>, the fifth animation frame, given to each spheroid as it is made.</item>
    ///         <item>Disassembly: <c>$11A1</c> (<c>LDD #$1502</c>, <c>STD $16,X</c>).</item>
    ///     </list>
    /// </remarks>
    internal const int CollisionMaskAnimationFrame = 4;

    /// <summary>The last animation frame the spheroid shows while it spins or escapes, counting from 0.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c> <c>CIRCLE</c>/<c>CIRC3L</c>, which start again after the fifth
    ///             animation frame.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    internal const int SpinLastAnimationFrame = 4;

    /// <summary>
    ///     The most <see cref="ArcadeFrameTimer">beats</see> a spheroid keeps changing its speed by the
    ///     same amounts before it picks new ones.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int AccelBeatsMax = 15;

    /// <summary>The strongest push to the left that a spheroid's sideways speed can change by.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int AccelXOffset = 16;

    /// <summary>How many different amounts a spheroid's sideways push can be.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int AccelXRandomRange = 32;

    /// <summary>The strongest push upwards that a spheroid's up-and-down speed can change by.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int AccelYOffset = 32;

    /// <summary>How many columns from the left wall a spheroid's left edge is when it starts there.</summary>
    /// <remarks>Disassembly: <c>$117D</c>, <c>LDA #$09</c>, where the wall is at <c>$07</c>.</remarks>
    private const int StartColumnsFromLeftWall = 2;

    /// <summary>How many columns from the right wall a spheroid's left edge is when it starts there.</summary>
    /// <remarks>Disassembly: <c>$1183</c>, <c>LDA #$87</c>, where the wall is drawn at <c>$90</c>.</remarks>
    private const int StartColumnsFromRightWall = 0x90 - 0x87;

    /// <summary>
    ///     How many different amounts a spheroid's up-and-down push can be. It is twice the sideways number, because a
    ///     column is 2 pixels wide and a row is 1 pixel tall.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRNAC</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int AccelYRandomRange = 64;

    /// <summary>How much a spheroid slows down sideways: this many 256ths of its speed.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRGO</c>.</item>
    ///         <item>Disassembly: <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>), the two <c>ASLB / ROLA</c> pairs at <c>$1294</c>.</item>
    ///     </list>
    /// </remarks>
    internal const int DampingSidewaysPer256 = 4;

    /// <summary>How much a spheroid slows down going up or down: this many 256ths of its speed, half as much as sideways.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRGO</c>.</item>
    ///         <item>Disassembly: <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>), the one <c>ASLB / ROLA</c> pair at <c>$12BC</c>.</item>
    ///     </list>
    /// </remarks>
    internal const int DampingUpAndDownPer256 = 2;

    /// <summary>
    ///     The most times in one <see cref="ArcadeFrameTimer">beat</see> the spheroid tries again to drop an enforcer. The
    ///     arcade has no limit, but there a wait of one spin every time could never happen.
    /// </summary>
    private const int DropTriesPerBeatMax = 256;

    /// <summary>The last animation frame the spheroid shows while it is dropping enforcers, counting from 0.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRC2L</c>, which starts again after its eighth animation frame.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int DropLastAnimationFrame = 7;

    /// <summary>How many times shorter a spheroid's wait between drops is once it has made its first drop.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRC2</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    private const int DropDelayRotationsDivisor = 4;

    /// <summary>
    ///     How big the spheroid is, in port pixels. It is the size of the spheroid's sprite.
    /// </summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SpheroidCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.SpheroidCollisionSize.Height));

    /// <summary>Times the spheroid's beats. The first is due at once.</summary>
    /// <remarks>Disassembly: <c>$D26F</c>, <c>LDA #$01</c>, the delay every new task starts with.</remarks>
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = ArcadeFrameTimer.CreateDue(SpheroidTuning.BeatIntervalArcadeFrames);

    private readonly int _dropDelayRotations;

    /// <summary>Which way the spheroid goes when it escapes: <see cref="DirectionSigns.Left" /> or <see cref="DirectionSigns.Right" />.</summary>
    private readonly int _escapeDirectionSignX;

    private readonly IGameEvents _gameEvents;

    /// <summary>Times the spheroid's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    private readonly Random _random;
    private readonly TextureSet _textureSet;

    /// <summary><see cref="ArcadeFrameTimer">Beats</see> left before the spheroid picks new amounts to change its speed by.</summary>
    private int _accelBeatsRemaining;

    /// <summary>The spheroid's sideways push. A negative number pushes it left.</summary>
    private int _accelX;

    /// <summary>The spheroid's up-and-down push. A negative number pushes it up.</summary>
    private int _accelY;

    /// <summary>Which animation frame is showing. It counts round as the spheroid spins.</summary>
    private int _animationFrameIndex;

    /// <summary>How many more times the spheroid spins before it drops its next enforcer.</summary>
    private int _dropRotationsRemaining;

    /// <summary>How many enforcers this spheroid still has to drop.</summary>
    private int _enforcersRemaining;

    /// <summary>True once the spheroid has stopped spinning and started dropping enforcers.</summary>
    private bool _isDropping;

    /// <summary>True once the spheroid is running sideways for the edge of the playfield, where it vanishes.</summary>
    private bool _isEscaping;

    private IntVector2 _position;

    /// <summary>How the spheroid runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>The fraction of a pixel left over from the last move, in 256ths of a pixel.</summary>
    private IntVector2 _remainderSubpixels;

    /// <summary>How far the spheroid goes sideways on each move, in 256ths of a column. A negative number is to the left.</summary>
    private int _velocityXSubpixels;

    /// <summary>How far the spheroid goes up or down on each move, in 256ths of a row. A negative number is up.</summary>
    private int _velocityYSubpixels;

    /// <summary>
    ///     Makes a spheroid at <paramref name="position" />, part of the way through a spin. It picks at random how many
    ///     enforcers it will drop.
    /// </summary>
    /// <param name="entityParams">
    ///     What the spheroid shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick how many enforcers it drops, how its speed changes and which way it escapes.
    /// </param>
    /// <param name="position">Where the spheroid's top-left corner is.</param>
    /// <param name="maxDropsX2">
    ///     This wave's limit for picking how many enforcers the spheroid drops. The most it can drop is
    ///     half of this.
    /// </param>
    /// <param name="dropDelayRotations">The most times this wave's spheroid spins before it drops an enforcer.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c> <c>ENFNUM</c> and <c>CDPTIM</c>: this wave's limit on enforcers
    ///             and its number of spins between drops.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    ///     There is no speed to pass in, on purpose. A spheroid's speed comes from the pushes it gives itself on each
    ///     <see cref="ArcadeFrameTimer">beat</see>, so there is no single number that could make it faster.
    /// </remarks>
    public Spheroid(
        EntityParams entityParams,
        IntVector2 position,
        int maxDropsX2,
        int dropDelayRotations)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _random = entityParams.Random;
        _dropDelayRotations = dropDelayRotations;
        // How many enforcers the spheroid may drop: a random number from 1 up to this wave's limit, halved and rounded up.
        var randomDrops = ArcadeRandom.PickUpTo(entityParams.Random, maxDropsX2);
        _enforcersRemaining = (randomDrops + 1) / 2;
        // Pick at random whether the spheroid will escape to the left or to the right.
        _escapeDirectionSignX = DirectionSigns.Right;
        var isEscapingLeft = entityParams.Random.Next(2) == 0;
        if (isEscapingLeft)
            _escapeDirectionSignX = DirectionSigns.Left;

        // How many times the spheroid spins before it first drops an enforcer.
        _dropRotationsRemaining = ArcadeRandom.PickUpTo(entityParams.Random, dropDelayRotations);
        // The spheroid starts on the last animation frame of a spin, so its first beat finishes a spin.
        _animationFrameIndex = SpinLastAnimationFrame;
        SetRandomAccelerations();
    }

    /// <summary>Alive until it is shot or it has escaped off the side. It is never Dying (see <see cref="Kill" />).</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the spheroid's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>Which animation frame is showing, counting from 0.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRCLE</c>, the pointer to the animation frame that is showing.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    internal int AnimationFrameIndex => _animationFrameIndex;

    /// <summary>True once the spheroid has started to escape off the side.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c>, the <c>CIRC3</c> escape.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    internal bool IsEscaping => _isEscaping;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. The spheroid moves when it is
    ///     time to, and on a <see cref="ArcadeFrameTimer">beat</see> its speed changes and it spins,
    ///     drops an enforcer or escapes.
    /// </summary>
    /// <param name="gameTime">Not used. The spheroid counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        // Everything stops when the player dies (ROM: $30F9, which ends every task).
        if (playField.IsLive() && playField.RobotsFrozen())
            return;

        MoveIfDue(playField);
        if (_beatArcadeFrameTimer.Tick(SpheroidTuning.BeatIntervalArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>
    ///     Draws the animation frame that is showing. The spheroid shimmers because it is drawn in palette indices whose
    ///     colours keep changing.
    /// </summary>
    /// <param name="spriteBatch">What the spheroid is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the spheroid takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>
    ///     The animation frame the spheroid is showing. The death burst is drawn from it (see
    ///     <see cref="IAnimationFrameSource" />).
    /// </summary>
    /// <returns>The animation frame that is showing.</returns>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.SpheroidAnimationFrameTextures[_animationFrameIndex % _textureSet.SpheroidAnimationFrameTextures.Length];
    }

    /// <inheritdoc />
    public Texture2D GetCollisionMaskTexture()
    {
        return _textureSet.SpheroidAnimationFrameTextures[CollisionMaskAnimationFrame];
    }

    /// <summary>Kills the spheroid at once.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c> <c>CIRKIL</c>, which plays a burst of 7 animation frames and then shows
    ///             "1000".
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>).</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Spheroid));
    }

    /// <inheritdoc />
    /// <remarks>A spheroid has no way to face, so it only stands still.</remarks>
    public void Face(Direction8 way)
    {
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It spins as it goes.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
        if (_runOff.IsNextFrameDue())
            _animationFrameIndex = (_animationFrameIndex + 1) % (SpinLastAnimationFrame + 1);
    }

    /// <summary>Keeps a speed within the top speed, and then slows it down a little.</summary>
    /// <param name="velocitySubpixels">The speed for each move, in 256ths of a column sideways or of a row up and down.</param>
    /// <param name="limitSubpixels">The top speed, measured the same way.</param>
    /// <param name="dampingPer256">How much it slows down, in 256ths of the speed.</param>
    /// <returns>The new speed.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c>, the second half of <c>CIRGO</c>.
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>). <c>COMA / COMB</c> turns the speed round
    ///             and makes it one lower before it is multiplied.
    ///         </item>
    ///     </list>
    /// </remarks>
    internal static int GetClampedAndDampedVelocity(int velocitySubpixels, int limitSubpixels, int dampingPer256)
    {
        velocitySubpixels = Math.Clamp(velocitySubpixels, -limitSubpixels, limitSubpixels);
        return velocitySubpixels + ((~velocitySubpixels * dampingPer256) >> ScreenSize.SubpixelBits);
    }

    /// <summary>
    ///     Changes the spheroid's speed for one <see cref="ArcadeFrameTimer">beat</see>. When its countdown runs out, it first
    ///     picks a new push at random. Then it adds the push, keeps the speed within the top speed, and slows it down a little.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRGO</c>.</item>
    ///         <item>Disassembly: <c>$11C9</c> to <c>$11D0</c>, then <c>UPDATE_SPHEROID_MOVEMENT_DELTAS</c> (<c>$1279</c>).</item>
    ///     </list>
    /// </remarks>
    private void ChangeSpeed()
    {
        if (--_accelBeatsRemaining <= 0)
            SetRandomAccelerations();

        _velocityXSubpixels = GetClampedAndDampedVelocity(_velocityXSubpixels + _accelX, SpheroidTuning.MaxVelocityXSubpixels,
            DampingSidewaysPer256);
        _velocityYSubpixels = GetClampedAndDampedVelocity(_velocityYSubpixels + _accelY, SpheroidTuning.MaxVelocityYSubpixels,
            DampingUpAndDownPer256);
    }

    /// <summary>Picks where a spheroid starts a wave: beside the left wall or the right wall, at any height.</summary>
    /// <param name="playfieldBounds">The inside of the playfield wall.</param>
    /// <param name="spawnPlacement">Picks the height.</param>
    /// <param name="random">Picks which wall.</param>
    /// <remarks>Disassembly: <c>INITIALISE_ALL_SPHEROIDS</c> (<c>$1168</c>), <c>$117D</c> to <c>$1189</c>.</remarks>
    internal static IntVector2 GetStartPosition(Rectangle playfieldBounds, SpawnPlacement spawnPlacement, Random random)
    {
        var position = spawnPlacement.PickRandomPosition(CollisionSizes.SpheroidCollisionSize);
        var isByLeftWall = random.Next(2) == 0;
        if (isByLeftWall)
            return position with { X = playfieldBounds.X + ScreenSize.ToPortPixelsFromColumns(StartColumnsFromLeftWall) };

        return position with { X = playfieldBounds.Right - ScreenSize.ToPortPixelsFromColumns(StartColumnsFromRightWall) };
    }

    /// <summary>Moves the spheroid when it is time to. Before the wave has started, it spins but does not move.</summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>ROM: <c>RRS22.ASM</c> <c>OPRC80</c>; <c>STATUS</c> bit 3.</remarks>
    private void MoveIfDue(PlayField playField)
    {
        if (!playField.RobotsFrozen() && _moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce(playField);
    }

    /// <summary>
    ///     What the spheroid does on its <see cref="ArcadeFrameTimer">beat</see>. It spins, drops enforcers or escapes, and its speed changes.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     Disassembly: <c>ANIMATE_SPHEROID</c> (<c>$11AF</c>). It runs straight on from spinning to dropping
    ///     (<c>DROP_ENFORCER</c>, <c>$11DB</c>), and from the last drop to escaping
    ///     (<c>TIME_FOR_SPHEROID_TO_EXIT_PRONTO</c>, <c>$1222</c>), in the same <see cref="ArcadeFrameTimer">beat</see>.
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        if (!_isEscaping)
            SpinOrDrop(playField);

        if (_isEscaping)
            ActOnEscapeBeat(playField);
        else
            ChangeSpeed();
    }

    /// <summary>Spins until the countdown to the dropping is over, and then drops enforcers.</summary>
    /// <param name="playField">The playfield.</param>
    private void SpinOrDrop(PlayField playField)
    {
        if (!_isDropping && IsSpinCountdownOver(playField))
        {
            _isDropping = true;
            SetRandomDropCountdown();
        }

        if (_isDropping)
            AdvanceDropping(playField);
    }

    /// <summary>
    ///     Shows the next animation frame of the spin. At the end of each spin it counts down to the first drop.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <returns>True when the countdown has run out. The animation frame is then left as it is.</returns>
    /// <remarks>Disassembly: <c>$11B1</c> to <c>$11C7</c>. The countdown waits for the wave to start.</remarks>
    private bool IsSpinCountdownOver(PlayField playField)
    {
        if (_animationFrameIndex < SpinLastAnimationFrame)
        {
            _animationFrameIndex++;
            return false;
        }

        if (!playField.RobotsFrozen() && --_dropRotationsRemaining <= 0)
            return true;

        _animationFrameIndex = 0;
        return false;
    }

    /// <summary>
    ///     Shows the next animation frame of a spheroid that is dropping enforcers. At the end of each spin it counts down, and
    ///     drops an enforcer when the count runs out, if there is room for one.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRC2</c>.</item>
    ///         <item>
    ///             Disassembly: <c>$11E5</c> to <c>$120E</c>. After a drop, or when there is no room, it picks a new countdown and
    ///             takes 1 off it at once, so a countdown of 1 drops another enforcer in the same
    ///             <see cref="ArcadeFrameTimer">beat</see>.
    ///         </item>
    ///     </list>
    /// </remarks>
    private void AdvanceDropping(PlayField playField)
    {
        if (_animationFrameIndex < DropLastAnimationFrame)
        {
            _animationFrameIndex++;
            return;
        }

        for (var tries = 0; tries < DropTriesPerBeatMax && --_dropRotationsRemaining <= 0; tries++)
        {
            DropEnforcerIfRoom(playField);
            if (_isEscaping)
                return; // The animation carries on from the frame it is on.

            SetRandomDropCountdown();
        }

        _animationFrameIndex = 0;
    }

    /// <summary>Drops an enforcer if the playfield has room for one. After its last enforcer the spheroid escapes.</summary>
    /// <param name="playField">The playfield.</param>
    private void DropEnforcerIfRoom(PlayField playField)
    {
        if (!playField.MidWaveSpawners.EnforcerSpawner.CanSpawn())
            return;

        playField.MidWaveSpawners.EnforcerSpawner.Spawn(_position);
        if (--_enforcersRemaining <= 0)
            StartEscape();
    }

    /// <summary>
    ///     Runs one <see cref="ArcadeFrameTimer">beat</see> of the escape. The spheroid shows its next animation frame. At the
    ///     end of each spin, it is taken off the field if it is close enough to a side wall.
    /// </summary>
    /// <param name="playField">The playfield, whose left and right edges the spheroid escapes to.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CIRC3L</c>.</item>
    ///         <item>Disassembly: <c>$1232</c> to <c>$1259</c>.</item>
    ///     </list>
    /// </remarks>
    private void ActOnEscapeBeat(PlayField playField)
    {
        if (_animationFrameIndex < SpinLastAnimationFrame)
        {
            _animationFrameIndex++;
            return;
        }

        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var isAtLeftExit = ScreenSize.ToWholeColumns(_position.X - bounds.X) <= SpheroidTuning.EscapeExitColumnsFromLeftWall;
        var isAtRightExit = ScreenSize.ToWholeColumns(_position.X - bounds.Right) >= -SpheroidTuning.EscapeExitColumnsFromRightWall;
        if (isAtLeftExit || isAtRightExit)
        {
            LifeState = EntityLifeState.Dead; // It vanishes at once, with no death burst (ROM: CIR4).
            return;
        }

        _animationFrameIndex = 0;
    }

    /// <summary>Makes one move, as long as it stays inside the wall (see <see cref="ObjectMover" />).</summary>
    /// <param name="playField">The playfield, whose walls the spheroid stays inside.</param>
    private void MoveOnce(PlayField playField)
    {
        var velocity = new IntVector2(_velocityXSubpixels * ScreenSize.ToPortPixelsFromColumns(1),
            _velocityYSubpixels * ScreenSize.ToPortPixelsFromArcadePixels(1));
        (_position, _remainderSubpixels) = ObjectMover.Move(_position, _remainderSubpixels, velocity, CollisionSize,
            playField.PlayfieldWall.PlayfieldBounds);
    }

    /// <summary>
    ///     Picks new random amounts to change the spheroid's speed by, sideways and up-and-down, and how many <see cref="ArcadeFrameTimer">beats</see> to
    ///     keep them for.
    /// </summary>
    /// <remarks>ROM: <c>CIRNAC</c>.</remarks>
    private void SetRandomAccelerations()
    {
        _accelX = _random.Next(0, AccelXRandomRange) - AccelXOffset;
        _accelY = _random.Next(0, AccelYRandomRange) - AccelYOffset;
        _accelBeatsRemaining = 1 + _random.Next(0, AccelBeatsMax);
    }

    /// <summary>Picks at random how many times the spheroid spins before its next drop.</summary>
    /// <remarks>ROM: <c>CIRC2</c>.</remarks>
    private void SetRandomDropCountdown()
    {
        _dropRotationsRemaining = ArcadeRandom.PickUpTo(_random, _dropDelayRotations / DropDelayRotationsDivisor);
    }

    /// <summary>Starts the escape. The spheroid stops going up or down and goes sideways at its top speed.</summary>
    /// <remarks>
    ///     Its animation frame is left as it is.
    ///     ROM: <c>CIRC3</c>. The arcade leaves the last animation frame of the drop showing, and the first <see cref="ArcadeFrameTimer">beat</see> of
    ///     the escape goes back to the first animation frame of the spin.
    /// </remarks>
    private void StartEscape()
    {
        _isEscaping = true;
        _velocityXSubpixels = _escapeDirectionSignX * SpheroidTuning.MaxVelocityXSubpixels;
        _velocityYSubpixels = 0;
    }
}
