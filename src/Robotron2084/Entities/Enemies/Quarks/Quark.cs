using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Quarks;

/// <summary>
///     A quark is a drifting robot that wanders the screen dropping tanks. Once it has dropped all its tanks, it
///     flees off the top or bottom edge.
/// </summary>
/// <seealso cref="Tank" />
/// <seealso cref="StripEffect" />
/// <remarks>
///     It acts on a <see cref="ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     It also moves steadily, timed by <see cref="_moveArcadeFrameTimer" />.
///     <list type="bullet">
///         <item>Original source: <c>RRTK4.ASM</c>, routine <c>SQUARE</c> (with <c>SQVEL</c>/<c>SQ3</c>)</item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$4BFB</c> (<c>ANIMATE_QUARK</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Quark" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Quark : IEntity, IAnimationFrameSource, ICollisionMaskSource, IRemovable, IRunsOff
{
    /// <summary>
    ///     The animation frame that a laser is tested against, counting from 0, whatever frame the quark is showing: the biggest
    ///     square it shows as it wanders.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQP4</c>, the fifth animation frame, given to each quark as it is made.</item>
    ///         <item>Disassembly: <c>$4B71</c> (<c>LDD #$50D2</c>, <c>STD $16,X</c>).</item>
    ///     </list>
    /// </remarks>
    internal const int CollisionMaskAnimationFrame = 4;

    /// <summary>
    ///     The range of the random number behind each either-or choice a quark makes: which way to drift, and which way to
    ///     flee. Each choice comes up half the time.
    /// </summary>
    private const int CoinFlipSides = 2;

    /// <summary>How many times shorter a quark's wait between tank drops is once it has dropped its first tank.</summary>
    private const int DropCountdownBeatsDivisor = 2;

    /// <summary>A quark starts anywhere across the playfield except this many columns next to the right wall.</summary>
    /// <remarks>Disassembly: <c>$4B51</c>, <c>LDA #$7E</c>, which is 126 of the arcade's 137 columns.</remarks>
    private const int StartColumnsShortOfRightWall = 137 - 0x7E;

    /// <summary>How many rows above the bottom wall a quark's top edge is when it starts there. It stands right against the wall.</summary>
    /// <remarks>Disassembly: <c>$4B4F</c>, <c>LDB #$DC</c>, where the wall is drawn at <c>$EB</c>.</remarks>
    private const int StartRowsAboveBottomWall = 0xEB - 0xDC;

    /// <summary>
    ///     The most times in one <see cref="ArcadeFrameTimer">beat</see> the quark tries again to drop a tank. The arcade has no
    ///     limit, but there a wait of one beat every time could never happen.
    /// </summary>
    private const int DropTriesPerBeatMax = 256;

    /// <summary>How many rows below the top wall a quark starts.</summary>
    /// <remarks>Disassembly: <c>$4B48</c>, <c>LDB #$1A</c>, where the wall is at <c>$18</c>.</remarks>
    private const int StartRowsBelowTopWall = 2;

    /// <summary>
    ///     How big the quark is, in port pixels. It is the size of the quark's sprite.
    /// </summary>
    private static readonly (int Width, int Height) CollisionSize = (
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.QuarkCollisionSize.Width),
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.QuarkCollisionSize.Height));

    /// <summary>Times the quark's <see cref="ArcadeFrameTimer">beats</see>.</summary>
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = ArcadeFrameTimer.CreateDue(QuarkTuning.BeatIntervalArcadeFrames);

    private readonly int _dropIntervalMaxBeats;

    private readonly IGameEvents _gameEvents;

    private readonly int _maxSpeed;

    /// <summary>Times the quark's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    private readonly Random _random;
    private readonly TextureSet _textureSet;

    /// <summary>Which animation frame of the quark's spin is showing.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>OPICT</c>, animation frames <c>SQP0</c> to <c>SQP8</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    private int _animationFrameIndex;

    /// <summary><see cref="ArcadeFrameTimer">Beats</see> left before the next tank drop is due.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>PD2</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    private int _dropBeatsRemaining;

    /// <summary>True once the quark has started dropping tanks. It stays true until every tank has been dropped.</summary>
    private bool _isDroppingTanks;

    /// <summary>True once the quark is fleeing up or down to the edge of the playfield, where it vanishes.</summary>
    private bool _isFleeing;

    /// <summary><see cref="ArcadeFrameTimer">Beats</see> left before the quark picks a new direction to drift in.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>PD7</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    private int _newDirectionBeatsRemaining;

    private IntVector2 _position;

    /// <summary>How the quark runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>The fraction of a pixel left over from the last move, in 256ths of a pixel.</summary>
    private IntVector2 _remainderSubpixels;

    /// <summary>True once the quark has picked its first direction, which it does before its first beat.</summary>
    /// <remarks>Disassembly: <c>$4B79</c>, as the quark is made.</remarks>
    private bool _hasPickedFirstDirection;

    /// <summary>How many tanks this quark still has left to drop.</summary>
    private int _tanksRemaining;

    /// <summary>How far the quark goes on each move, sideways and up or down, in 256ths of a pixel.</summary>
    private IntVector2 _velocitySubpixels;

    /// <summary>
    ///     Makes a quark at <paramref name="position" />. It picks at random how many tanks it will drop, and how long it
    ///     waits before the first.
    /// </summary>
    /// <param name="entityParams">
    ///     What the quark shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick how many tanks it drops, how it drifts and which way it flees.
    /// </param>
    /// <param name="position">Where the quark's top-left corner is.</param>
    /// <param name="settings">What this wave sets for its quarks: how many tanks they drop, how long they wait between drops, and how fast they drift.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRTK4.ASM</c> <c>ENFNUM</c>, <c>TDPTIM</c> and <c>SQSPD</c>: this wave's limit on
    ///             tanks, its wait between drops and its top drifting speed.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    public Quark(
        EntityParams entityParams,
        IntVector2 position,
        QuarkWaveParams settings)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _random = entityParams.Random;
        _dropIntervalMaxBeats = settings.DropIntervalMaxBeats;
        _maxSpeed = settings.MaxSpeed;
        // How many tanks the quark may drop: a random number up to this wave's limit, halved and rounded up (ROM: PD3).
        var randomDrops = ArcadeRandom.PickUpTo(entityParams.Random, settings.MaxDropsX2);
        _tanksRemaining = (randomDrops + 1) / 2;
        // The wait before the first tank drop. It counts down once each time the animation starts again, not once a beat (ROM: PD2).
        _dropBeatsRemaining = ArcadeRandom.PickUpTo(entityParams.Random, settings.DropIntervalMaxBeats);
    }

    /// <summary>Alive until it is shot or flees off the field. It is never Dying (see <see cref="Kill" />).</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the quark's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. The quark moves when it is
    ///     time to, and on a <see cref="ArcadeFrameTimer">beat</see> it shows its next animation frame,
    ///     may pick a new way to drift, and may drop a tank.
    /// </summary>
    /// <param name="gameTime">Not used. The quark counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        PickFirstDirectionIfNeeded(playField);

        // Everything stops when the player dies (ROM: $30F9, which ends every task).
        if (playField.IsLive() && playField.RobotsFrozen())
            return;

        MoveIfDue(playField);
        if (_beatArcadeFrameTimer.Tick(QuarkTuning.BeatIntervalArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>Draws the animation frame that is showing.</summary>
    /// <param name="spriteBatch">What the quark is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the quark takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>
    ///     The animation frame the quark is showing. The death burst is drawn from it (see
    ///     <see cref="IAnimationFrameSource" />).
    /// </summary>
    /// <returns>The animation frame that is showing.</returns>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.QuarkAnimationFrameTextures[_animationFrameIndex];
    }

    /// <inheritdoc />
    public Texture2D GetCollisionMaskTexture()
    {
        return _textureSet.QuarkAnimationFrameTextures[CollisionMaskAnimationFrame];
    }

    /// <summary>Kills the quark at once.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQKIL</c>, which plays the quark's own shrinking burst.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Quark));
    }

    /// <inheritdoc />
    /// <remarks>A quark has no way to face, so it only stands still.</remarks>
    public void Face(Direction8 way)
    {
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It spins as it goes, as it does when it travels.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
        if (_runOff.IsNextFrameDue())
            _animationFrameIndex = (_animationFrameIndex + 1) % QuarkTuning.TravelAnimationFrames;
    }

    /// <summary>Picks where a quark starts a wave: anywhere along the top wall or the bottom wall.</summary>
    /// <param name="playfieldBounds">The inside of the playfield wall.</param>
    /// <param name="spawnPlacement">Picks how far along the wall.</param>
    /// <param name="random">Picks the top or the bottom.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRTK4.ASM</c> <c>SQST1</c> and <c>SQST2</c> (<c>YMIN+2</c> or
    ///             <c>YMAX-14</c>, then a random place along the wall).
    ///         </item>
    ///         <item>Disassembly: <c>$4B48</c> to <c>$4B5A</c>.</item>
    ///     </list>
    /// </remarks>
    internal static IntVector2 GetStartPosition(Rectangle playfieldBounds, SpawnPlacement spawnPlacement, Random random)
    {
        var columns = (playfieldBounds.Width / ScreenSize.ToPortPixelsFromColumns(1)) - StartColumnsShortOfRightWall;
        var x = playfieldBounds.X + ScreenSize.ToPortPixelsFromColumns(spawnPlacement.PickRandomPart(columns));
        var startsAtTop = random.Next(2) == 0;
        var y = playfieldBounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(StartRowsAboveBottomWall);
        if (startsAtTop)
            y = playfieldBounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(StartRowsBelowTopWall);

        return new IntVector2(x, y);
    }

    private void PickFirstDirectionIfNeeded(PlayField playField)
    {
        if (_hasPickedFirstDirection)
            return;

        _hasPickedFirstDirection = true;
        SetRandomVelocity(playField.GetPlayfieldBounds());
    }

    /// <summary>Moves the quark when it is time to. Before the wave has started, it spins but does not move.</summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>ROM: <c>RRS22.ASM</c> <c>OPRC80</c>; <c>STATUS</c> bit 3.</remarks>
    private void MoveIfDue(PlayField playField)
    {
        if (!playField.RobotsFrozen() && _moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce(playField);
    }

    /// <summary>
    ///     What the quark does on its <see cref="ArcadeFrameTimer">beat</see>. It spins, drops tanks or flees, and picks a new direction when its countdown runs out.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     Disassembly: <c>ANIMATE_QUARK</c> (<c>$4BFB</c>). It runs straight on from spinning to dropping
    ///     (<c>SET_TANK_SPAWN_COUNTDOWN</c>, <c>$4C24</c>), and from the last drop to fleeing (<c>$4C6F</c>), in the same
    ///     <see cref="ArcadeFrameTimer">beat</see>.
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        if (!_isFleeing)
            SpinOrDrop(playField);

        if (_isFleeing)
            ActOnFleeBeat(playField);
        else if (--_newDirectionBeatsRemaining <= 0)
            SetRandomVelocity(playField.GetPlayfieldBounds());
    }

    /// <summary>Spins until the countdown to the dropping is over, and then drops tanks.</summary>
    /// <param name="playField">The playfield.</param>
    private void SpinOrDrop(PlayField playField)
    {
        if (!_isDroppingTanks && IsSpinCountdownOver(playField))
        {
            _isDroppingTanks = true;
            SetRandomDropCountdown();
        }

        if (_isDroppingTanks)
            AdvanceDropping(playField);
    }

    /// <summary>
    ///     Shows the next animation frame of the spin. At the end of each spin it counts down to when it starts dropping tanks.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <returns>True when the countdown has run out. The animation frame is then left as it is.</returns>
    /// <remarks>Disassembly: <c>$4BFD</c> to <c>$4C13</c>. The countdown waits for the wave to start.</remarks>
    private bool IsSpinCountdownOver(PlayField playField)
    {
        if (_animationFrameIndex < QuarkTuning.TravelAnimationFrames - 1)
        {
            _animationFrameIndex++;
            return false;
        }

        if (!playField.RobotsFrozen() && --_dropBeatsRemaining <= 0)
            return true;

        _animationFrameIndex = 0;
        return false;
    }

    /// <summary>
    ///     Counts down once, and drops a tank when the count runs out, if there is room for one. Then it shows the next
    ///     animation frame.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQ2</c> and <c>SQ2L</c>.</item>
    ///         <item>
    ///             Disassembly: <c>$4C2E</c> to <c>$4C5E</c>. After a drop, or when there is no room, it picks a new countdown and
    ///             takes 1 off it at once, so a countdown of 1 drops another tank in the same
    ///             <see cref="ArcadeFrameTimer">beat</see>.
    ///         </item>
    ///     </list>
    /// </remarks>
    private void AdvanceDropping(PlayField playField)
    {
        for (var tries = 0; tries < DropTriesPerBeatMax && --_dropBeatsRemaining <= 0; tries++)
        {
            DropTankIfRoom(playField);
            if (_isFleeing)
                return;

            SetRandomDropCountdown();
        }

        _animationFrameIndex = (_animationFrameIndex + 1) % QuarkTuning.TotalAnimationFrames;
    }

    /// <summary>Drops a tank if the playfield has room for one. After its last tank the quark flees.</summary>
    /// <param name="playField">The playfield.</param>
    private void DropTankIfRoom(PlayField playField)
    {
        if (!playField.MidWaveSpawners.TankSpawner.CanSpawn())
            return;

        DropTank(playField);
        if (--_tanksRemaining <= 0)
            StartFlee();
    }

    /// <summary>
    ///     Drops a tank a little to the right of the quark and below it. It is one row lower when the quark is against the top
    ///     wall. The quark drifts by parts of a pixel, but the tank starts on a whole column and row.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>Disassembly: <c>SPAWN_TANK</c> (<c>$4CAC</c>), <c>$4CD4</c> to <c>$4CDB</c>.</remarks>
    private void DropTank(PlayField playField)
    {
        var bounds = playField.GetPlayfieldBounds();
        var column = ScreenSize.ToWholeColumns(_position.X - bounds.X);
        var row = ScreenSize.ToWholeRows(_position.Y - bounds.Y);
        var rowOffset = TankTuning.BirthOffsetRowsOffTopWall;
        var isAgainstTopWall = row == 0;
        if (isAgainstTopWall)
            rowOffset = TankTuning.BirthOffsetRowsOnTopWall;

        playField.MidWaveSpawners.TankSpawner.Spawn(new IntVector2(
            bounds.X + ScreenSize.ToPortPixelsFromColumns(column + TankTuning.BirthOffsetColumns),
            bounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(row + rowOffset)));
    }

    /// <summary>Picks at random the wait before the next drop. This is done even when no tank could be dropped.</summary>
    /// <remarks>Disassembly: <c>SET_TANK_SPAWN_COUNTDOWN</c> (<c>$4C24</c>).</remarks>
    private void SetRandomDropCountdown()
    {
        _dropBeatsRemaining = ArcadeRandom.PickUpTo(_random, (_dropIntervalMaxBeats / DropCountdownBeatsDivisor) + 1);
    }

    /// <summary>Picks at random how fast the quark drifts, either sideways or up-and-down.</summary>
    /// <param name="scale">The arcade's number that the random speed is multiplied by.</param>
    /// <param name="isPositive">True to drift right or down, false to drift left or up.</param>
    /// <param name="coordinateUnitArcadePixels">
    ///     How many arcade pixels one of the arcade's units is: 2 for a column, 1 for a
    ///     row.
    /// </param>
    /// <returns>How far the quark goes on each move, in 256ths of a pixel. It is negative for left or up.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQVEL</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_QUARK</c> (<c>$4BFB</c>).</item>
    ///     </list>
    ///     The arcade counts across the screen in columns, which are 2 pixels wide, and down the screen in rows,
    ///     which are 1 pixel tall. So its sideways number of 4 and its up-and-down number of 8 give the same speed
    ///     on the screen.
    /// </remarks>
    private int GetAxisVelocitySubpixels(int scale, bool isPositive, int coordinateUnitArcadePixels)
    {
        var randomSpeed = ArcadeRandom.PickUpTo(_random, _maxSpeed);
        var subpixels = randomSpeed * scale * ScreenSize.ToPortPixelsFromArcadePixels(coordinateUnitArcadePixels);
        return isPositive ? subpixels : -subpixels;
    }

    /// <summary>
    ///     Runs one <see cref="ArcadeFrameTimer">beat</see> of fleeing. The animation runs backwards. Each time it gets back to
    ///     the start, the quark is taken off the field if it is close enough to the top or bottom wall.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQ3L</c>.</item>
    ///         <item>Disassembly: <c>MAKE_QUARK_VAMOOSE</c> (<c>$4C7F</c>).</item>
    ///     </list>
    /// </remarks>
    private void ActOnFleeBeat(PlayField playField)
    {
        if (_animationFrameIndex > 0)
        {
            _animationFrameIndex--;
            return;
        }

        var bounds = playField.GetPlayfieldBounds();
        var isAtTopExit = ScreenSize.ToWholeRows(_position.Y - bounds.Y) <= QuarkTuning.FleeExitLowRows;
        var isAtBottomExit = ScreenSize.ToWholeRows(_position.Y - bounds.Bottom) >= -QuarkTuning.FleeExitHighRows;
        if (isAtTopExit || isAtBottomExit)
        {
            LifeState = EntityLifeState.Dead;
            return;
        }

        _animationFrameIndex = QuarkTuning.TotalAnimationFrames - 1;
    }

    /// <summary>Makes one move, as long as it stays inside the wall (see <see cref="ObjectMover" />).</summary>
    /// <param name="playField">The playfield, whose walls the quark stays inside.</param>
    private void MoveOnce(PlayField playField)
    {
        (_position, _remainderSubpixels) = ObjectMover.Move(_position, _remainderSubpixels, _velocitySubpixels, CollisionSize,
            playField.GetPlayfieldBounds());
    }

    /// <summary>
    ///     Picks at random a new way and speed to drift, and how many <see cref="ArcadeFrameTimer">beats</see> to keep it for. A quark that is close to a
    ///     wall always drifts away from that wall.
    /// </summary>
    /// <param name="bounds">The inside of the playfield wall.</param>
    private void SetRandomVelocity(Rectangle bounds)
    {
        var columnsFromLeft = ScreenSize.ToWholeColumns(_position.X - bounds.X);
        var columnsFromRight = -ScreenSize.ToWholeColumns(_position.X - bounds.Right);
        var rowsFromTop = ScreenSize.ToWholeRows(_position.Y - bounds.Y);
        var rowsFromBottom = -ScreenSize.ToWholeRows(_position.Y - bounds.Bottom);

        var xPositive = columnsFromLeft <= QuarkTuning.WallMarginLeftColumns
                        || (columnsFromRight > QuarkTuning.WallMarginRightColumns && _random.Next(CoinFlipSides) == 0);
        var yPositive = rowsFromTop <= QuarkTuning.WallMarginTopRows
                        || (rowsFromBottom > QuarkTuning.WallMarginBottomRows && _random.Next(CoinFlipSides) != 0);

        _velocitySubpixels = new IntVector2(
            GetAxisVelocitySubpixels(QuarkTuning.VelocityXScale, xPositive, ScreenSize.ArcadePixelsPerByte),
            GetAxisVelocitySubpixels(QuarkTuning.VelocityYScale, yPositive, 1));

        _newDirectionBeatsRemaining = 1 + _random.Next(QuarkTuning.NewDirectionMaxBeats);
    }

    /// <summary>
    ///     Starts the quark fleeing. It stops going sideways and goes straight up or straight down at a set speed.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c>, routine <c>SQ3</c></item>
    ///         <item>
    ///             Disassembly: <c>asm/robomame.asm</c> at <c>$4C6F</c>, which sets the sideways speed to 0 and the
    ///             up-and-down speed to plus or minus <c>$0200</c>, and then runs on into <c>MAKE_QUARK_VAMOOSE</c>
    ///             (<c>$4C7F</c>)
    ///         </item>
    ///     </list>
    /// </remarks>
    private void StartFlee()
    {
        _isFleeing = true;
        var subpixels = QuarkTuning.FleeVelocityRom * ScreenSize.ToPortPixelsFromArcadePixels(1);
        var verticalSubpixels = -subpixels;
        var isFleeingDown = _random.Next(CoinFlipSides) == 0;
        if (isFleeingDown)
            verticalSubpixels = subpixels;

        _velocitySubpixels = new IntVector2(0, verticalSubpixels);
    }
}
