using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Hulks;

/// <summary>A hulk is a huge, tough robot that can't be killed by shooting it. A shot just knocks it back.</summary>
/// <seealso cref="Player" />
/// <seealso cref="FamilyMember" />
/// <remarks>
///     It slowly stomps after you, after a family member, or off into a corner.
///     It acts on a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRH11.ASM</c>, routine <c>HULK</c> (with <c>HULKND</c>, <c>HULKIL</c>
///             sub-blocks)
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> at <c>ANIMATE_HULK</c> (<c>$003E</c>), with movement in
///             <c>HULK_MOVE_HORIZONTALLY</c>/<c>MAKE_HULK_MOVE_VERTICALLY</c> and direction changes in
///             <c>HULK_CHANGE_DIRECTION</c>
///         </item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.HulkKnockedBack" /> to the <see cref="IGameEvents" /> it is given. A hulk cannot be killed, so it never announces a kill.
///     </para>
/// </remarks>
public sealed class Hulk : IEntity, IAnimationFrameSource, IWaveStartRobot, IRunsOff
{
    /// <summary>
    ///     How far past the right wall, in columns, the spot a hulk heads for can be before it wraps round to the left wall.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HNDX1</c>, <c>CMPA #XMAX / CMPA #XMAX+$40 / LDA #XMIN</c>.</item>
    ///         <item>
    ///             Disassembly: <c>$012D</c> to <c>$0135</c>, <c>CMPA #$8F / BLS / CMPA #$CF / BLS / LDA #$07</c>. <c>$8F</c>
    ///             is the
    ///             right wall and <c>$CF</c> is 64 columns past it.
    ///         </item>
    ///     </list>
    /// </remarks>
    private const int DestinationWrapColumnsPastRightWall = 0xCF - 0x90;

    /// <summary>
    ///     How far above the top wall, in rows, the spot a hulk heads for can be before it wraps round to the bottom wall.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HNDY</c>.</item>
    ///         <item>
    ///             Disassembly: <c>$014D</c> to <c>$0151</c>, <c>CMPA #$06 / BCC / LDA #$EA</c>. The top wall is at row
    ///             <c>$18</c>,
    ///             which is 18 rows below row 6, and <c>$EA</c> is the bottom wall.
    ///         </item>
    ///     </list>
    /// </remarks>
    private const int DestinationWrapRowsAboveTopWall = 0x18 - 0x06;

    /// <summary>How long the arcade's routine sleeps between one look at whether the game is live and the next.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HULK</c> ("WAIT FOR STATUS TO GO"),
    ///             <c>
    ///                 BITA #$7F / BEQ
    ///                 HULKL / NAP 8,HULK
    ///             </c>
    ///             , which runs on into its first step with no more sleep.
    ///         </item>
    ///         <item>Disassembly: <c>$0030</c>.</item>
    ///     </list>
    /// </remarks>
    private const int LivePollArcadeFrames = 8;

    /// <summary>One more than the most steps a hulk may take before it picks a new direction.</summary>
    private const int NewDirectionStepsMaxExclusive = 33;

    /// <summary>The fewest steps a hulk takes before it picks a new direction.</summary>
    private const int NewDirectionStepsMin = 1;

    /// <summary>How many columns past the right wall the phantom target is (see <see cref="GetPhantomTargetPosition" />).</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULKND</c>, which follows the hulk's target pointer without checking it.</item>
    ///         <item>Disassembly: the byte <c>$C8</c> at <c>$7E05</c>, read as a column. The right wall is drawn at column <c>$90</c>.</item>
    ///     </list>
    /// </remarks>
    private const int PhantomColumnsPastRightWall = 0xC8 - 0x90;

    /// <summary>How many rows above the top wall the phantom target is (see <see cref="GetPhantomTargetPosition" />).</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULKND</c>, which follows the hulk's target pointer without checking it.</item>
    ///         <item>Disassembly: the byte <c>$13</c> at <c>$7E06</c>, read as a row. The top wall is at row <c>$18</c>.</item>
    ///     </list>
    /// </remarks>
    private const int PhantomRowsAboveTopWall = 0x18 - 0x13;

    /// <summary>How many times further than usual a hard shove sends the hulk.</summary>
    /// <remarks>Disassembly: <c>$00C1</c>, <c>ASLA</c>, and <c>$00CE</c>, <c>ASLB</c>.</remarks>
    private const int ShoveDoubleFactor = 2;

    /// <summary>How far the longer sideways step goes, in arcade pixels. It is the second and fourth step of the walk pattern.</summary>
    private const int SidewaysLongStepArcadePixels = 4;

    /// <summary>How far the shorter sideways step goes, in arcade pixels. It is the first and third step of the walk pattern.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> the horizontal animation tables (<c>HLKAL</c>/<c>HLKAR</c>).</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_HULK</c> (<c>$003E</c>).</item>
    ///     </list>
    /// </remarks>
    private const int SidewaysShortStepArcadePixels = 3;

    /// <summary>One sideways shove in this many is a hard one.</summary>
    /// <remarks>Disassembly: <c>$00BD</c>, <c>TST $84 / BMI</c>.</remarks>
    private const int SidewaysShoveRandomRange = 2;

    /// <summary>
    ///     The hulk does not head exactly for its target. The spot it heads for can be off to the right or below by up to one less than
    ///     this many columns or rows.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HND0</c> (sideways) and <c>HNDY</c> (up and down), <c>ANDA #$1F / ADDA #-$10</c>.</item>
    ///         <item>
    ///             Disassembly: <c>HULK_MOVE_HORIZONTALLY</c> (<c>$0125</c>) and <c>MAKE_HULK_MOVE_VERTICALLY</c> (
    ///             <c>$0145</c>),
    ///             <c>ANDA #$1F / ADDA #$F0</c>, added to the column or the row of the target's top-left corner.
    ///         </item>
    ///     </list>
    /// </remarks>
    private const int TargetOffsetMaxExclusive = 16;

    /// <summary>
    ///     The furthest to the left or above its target that the spot the hulk heads for can be, in columns or rows (see
    ///     <see cref="TargetOffsetMaxExclusive" />). It is negative.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HND0</c> (sideways) and <c>HNDY</c> (up and down), <c>ANDA #$1F / ADDA #-$10</c>.</item>
    ///         <item>Disassembly: <c>$0125</c> and <c>$0145</c>, <c>ADDA #$F0</c>.</item>
    ///     </list>
    /// </remarks>
    private const int TargetOffsetMin = -16;

    /// <summary>A shove up or down is a hard one when its random number is below this.</summary>
    /// <remarks>Disassembly: <c>$00CA</c>, <c>CMPA #$C0 / BCC</c>.</remarks>
    private const int VerticalShoveDoubledBelow = 0xC0;

    /// <summary>The random number for a shove up or down is from 0 up to one less than this.</summary>
    private const int VerticalShoveRandomRange = 256;

    /// <summary>How far every step up or down goes, in arcade pixels.</summary>
    private const int VerticalStepArcadePixels = 2;

    /// <summary>How many steps make up the walk pattern.</summary>
    private const int WalkPatternLength = 4;

    /// <summary>
    ///     How big the hulk is, in port pixels. It is the size of the hulk's sprite.
    /// </summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HulkCollisionSize.Height));

    /// <summary>
    ///     The walk animation frames for each direction, in the order they are shown, as places in
    ///     <see cref="TextureSet.HulkAnimationFrameTextures" />.
    /// </summary>
    /// <remarks>
    ///     Each direction shows four animation frames, and the first and third are the same one. So each direction
    ///     uses three of the nine: left uses the 1st, 2nd and 3rd, right uses the 7th, 8th and 9th, and up and down both use
    ///     the 4th, 5th and 6th (ROM: <c>HLKAL</c>/<c>HLKAR</c>/<c>HLKAD</c>/<c>HLKAU</c>, animation frames <c>HLKLP1</c>).
    /// </remarks>
    private static readonly ImmutableArray<int> LeftAnimationFrames = [0, 1, 0, 2];

    private static readonly ImmutableArray<int> RightAnimationFrames = [6, 7, 6, 8];
    private static readonly ImmutableArray<int> VerticalAnimationFrames = [3, 4, 3, 5];

    /// <summary>The time from one <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> to the next.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> the wave's <c>HLKSPD</c> frame count.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_HULK</c> (<c>$003E</c>).</item>
    ///     </list>
    /// </remarks>
    private readonly int _moveDelayArcadeFrames;

    private readonly IContactTestStrategy _contactTestStrategy;
    private readonly IGameEvents _gameEvents;
    private readonly Func<IntVector2> _getTargetPosition;

    private readonly Random _random;
    private readonly TextureSet _textureSet;

    /// <summary>Which animation frame is showing, as a place in the texture set's hulk animation frames.</summary>
    private int _animationFrameIndex;

    private ArcadeFrameTimer _beatArcadeFrameTimer = new();

    /// <summary>True when the hulk has moved and has not yet looked for a family member under its feet.</summary>
    private bool _hasMovedSinceStompCheck;

    private bool _hasPickedFirstDirection;
    private bool _isMovingHorizontally;

    private int _newDirectionStepsRemaining;

    /// <summary>The inside of the wall as it was on the last update, for keeping the hulk inside it.</summary>
    private Rectangle? _playfieldBounds;

    private IntVector2 _position;

    /// <summary>How the hulk runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>Which step of the walk pattern comes next.</summary>
    private int _walkCycleIndex;

    /// <summary>Makes a hulk. It picks its first direction when the game goes live.</summary>
    /// <param name="entityParams">
    ///     What the hulk shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick how many steps it takes before it turns, and move its direction a little.
    /// </param>
    /// <param name="position">Where the hulk's top-left corner is.</param>
    /// <param name="moveDelayArcadeFrames">
    ///     How long the hulk waits between steps (ROM: <c>HLKSPD</c>). A bigger number makes a
    ///     slower hulk.
    /// </param>
    /// <param name="getTargetPosition">
    ///     Gives the place the hulk is heading for now.
    ///     <see cref="WaveStartHulkSpawnStrategy" /> decides what that is: the player, a family member, or a spot off the
    ///     corner of the playfield.
    /// </param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HLKSPD</c>. The time between <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> is set by the wave
    ///             of a second.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_HULK</c> (<c>$003E</c>).</item>
    ///     </list>
    /// </remarks>
    public Hulk(
        EntityParams entityParams,
        IntVector2 position,
        int moveDelayArcadeFrames,
        Func<IntVector2> getTargetPosition)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _contactTestStrategy = entityParams.ContactTestStrategy;
        _position = position;
        _random = entityParams.Random;
        _moveDelayArcadeFrames = moveDelayArcadeFrames;
        _getTargetPosition = getTargetPosition;
        _newDirectionStepsRemaining = GetRandomNewDirectionSteps();
        Direction = Direction8.Up; // Up is only a stand-in. When the hulk first picks a direction, this changes to left or right.
        _animationFrameIndex = VerticalAnimationFrames[0];
    }

    /// <summary>Always Alive. A hulk cannot be killed, so it is never Dying or Dead.</summary>
    public EntityLifeState LifeState => EntityLifeState.Alive;

    /// <summary>Where the hulk's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULK</c>, the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_HULK</c> (<c>$003E</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>Which animation frame is showing, as a place in <see cref="TextureSet.HulkAnimationFrameTextures" />.</summary>
    internal int AnimationFrameIndex => _animationFrameIndex;

    /// <summary>Which way the hulk is walking.</summary>
    internal Direction8 Direction { get; private set; }

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. On a
    ///     <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> the hulk takes a step.
    /// </summary>
    /// <param name="gameTime">Not used. The hulk counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     If the wall is in the way, it does not step and picks a new direction.
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        _playfieldBounds = playField.PlayfieldWall.PlayfieldBounds;
        if (playField.RobotsFrozen())
            return;

        if (!_hasPickedFirstDirection)
        {
            SetFirstDirection(playField);
            return;
        }

        if (_beatArcadeFrameTimer.Tick(_moveDelayArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>Draws the walk animation frame that is showing.</summary>
    /// <param name="spriteBatch">What the hulk is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>Shoves the hulk the way the laser that hit it was going. A shove that would put any of it in the wall does not move it at all.</summary>
    /// <param name="direction">The way the laser was going, as one of the eight directions.</param>
    /// <remarks>
    ///     A sideways shove is 1 column, and 2 about half the time. A shove up or down is 1 row, and 2 about three quarters of the
    ///     time.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULKIL</c>.</item>
    ///         <item>Disassembly: <c>HULK_BULLET_COLLISION_HANDLER</c> (<c>$00B6</c>).</item>
    ///     </list>
    /// </remarks>
    public void ApplyKnockback(Direction8 direction)
    {
        var unitVector = direction.ToIntVector();
        var columns = unitVector.X;
        var isSidewaysShoveDoubled = _random.Next(SidewaysShoveRandomRange) == 0;
        if (isSidewaysShoveDoubled)
            columns *= ShoveDoubleFactor;

        var rows = unitVector.Y;
        var isVerticalShoveDoubled = _random.Next(VerticalShoveRandomRange) < VerticalShoveDoubledBelow;
        if (isVerticalShoveDoubled)
            rows *= ShoveDoubleFactor;

        var position = _position + new IntVector2(ScreenSize.ToPortPixelsFromColumns(columns), ScreenSize.ToPortPixelsFromArcadePixels(rows));
        var shovedBox = new Rectangle(position.X, position.Y, CollisionSize.Width, CollisionSize.Height);
        if (_playfieldBounds is not { } bounds || WallLimits.IsClearOfWall(bounds, shovedBox))
        {
            _position = position;
            _hasMovedSinceStompCheck = true;
        }

        _gameEvents.Raise(new GameEvent(GameEventKind.HulkKnockedBack, Position));
    }

    /// <summary>
    ///     Picks the hulk's first direction and sets the time of its first step, on the <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see> the game goes live. The <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> timer is set so
    ///     that it comes due when that time has gone by.
    /// </summary>
    /// <param name="playField">The playfield, which works out how long the wait is.</param>
    public void BeginPlay(PlayField playField)
    {
        SetFirstDirection(playField);
        _beatArcadeFrameTimer = playField.WaveStartPhase.CreateFirstBeatTimer(LivePollArcadeFrames, 0, _moveDelayArcadeFrames);
    }

    /// <summary>The box the hulk takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>The walk animation frame the hulk is showing. The appear effect needs it.</summary>
    /// <remarks>A hulk is never blown apart, but it does appear at the start of a wave.</remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.HulkAnimationFrameTextures[_animationFrameIndex];
    }

    /// <inheritdoc />
    /// <remarks>A slanting way shows the hulk side on, as his walk up and down faces the screen.</remarks>
    public void Face(Direction8 way)
    {
        Direction = way.ToIntVector().X switch
        {
            < 0 => Direction8.Left,
            > 0 => Direction8.Right,
            _ => way
        };
        _walkCycleIndex = 0;
        _animationFrameIndex = GetFrames(Direction)[0];
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        Face(way);
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It faces the way it runs, and each step of its walk shows the next frame of the walk that way.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
        if (!_runOff.IsNextFrameDue())
            return;

        _animationFrameIndex = GetFrames(Direction)[_walkCycleIndex];
        _walkCycleIndex = (_walkCycleIndex + 1) % WalkPatternLength;
    }

    /// <summary>Gets the walk animation frames for a direction, in the order they are shown.</summary>
    /// <param name="direction">The way the hulk is walking.</param>
    internal static ImmutableArray<int> GetFrames(Direction8 direction)
    {
        return direction switch
        {
            Direction8.Left => LeftAnimationFrames,
            Direction8.Right => RightAnimationFrames,
            _ => VerticalAnimationFrames // Walking up and walking down use the same animation frames, as in the arcade.
        };
    }

    /// <summary>
    ///     Works out where a hulk with nothing real to stalk heads for: a fixed spot off the top-right corner of the
    ///     playfield. Such a hulk drifts to that corner and stays near it.
    /// </summary>
    /// <param name="playfieldBounds">The inside of the playfield wall, in port pixels.</param>
    /// <returns>The spot, in port pixels. It is outside the wall.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HULKND</c>, which follows the hulk's target pointer without checking
    ///             it.
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>$010D</c>, <c>LDY [$09,U]</c>. A hulk whose search of the family list found nobody holds a
    ///             target of 0, so this reads the two bytes at <c>$0000</c> and gets <c>$7E01</c>, which is not an object. The
    ///             hulk
    ///             takes the bytes at <c>$7E05</c> and <c>$7E06</c> (<c>$C8</c> and <c>$13</c>) as that object's column and
    ///             row.
    ///         </item>
    ///     </list>
    /// </remarks>
    internal static IntVector2 GetPhantomTargetPosition(Rectangle playfieldBounds)
    {
        return new IntVector2(
            playfieldBounds.Right + ScreenSize.ToPortPixelsFromColumns(PhantomColumnsPastRightWall),
            playfieldBounds.Y - ScreenSize.ToPortPixelsFromArcadePixels(PhantomRowsAboveTopWall));
    }

    /// <summary>Gets how far a sideways step goes. Sideways steps go short, long, short, long.</summary>
    /// <param name="walkCycleIndex">The step of the walk's cycle, counting from 0.</param>
    /// <returns>The length of the step, in arcade pixels.</returns>
    internal static int GetSidewaysStepArcadePixels(int walkCycleIndex)
    {
        var isShortStep = walkCycleIndex % 2 == 0;
        return isShortStep ? SidewaysShortStepArcadePixels : SidewaysLongStepArcadePixels;
    }

    /// <summary>Finds the first living electrode this hulk is walking onto. The electrode dies; the hulk walks on.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>The meeting, or null when the hulk touches none.</returns>
    /// <remarks>Original source: <c>RRP8.ASM</c> <c>PSTKIL</c>.</remarks>
    internal HulkHitElectrodeResult? GetElectrodeHit(ElectrodeList electrodes)
    {
        if (electrodes.GetFirstAliveTouching(this, _contactTestStrategy) is not { } electrode)
            return null;

        return new HulkHitElectrodeResult(this, electrode);
    }

    /// <summary>
    ///     Finds the family member this hulk has just trodden on. They die at once and leave a skull. A hulk treads on somebody only
    ///     by moving, and on no more than one of them each time it moves.
    /// </summary>
    /// <param name="familyList">The family.</param>
    /// <returns>The meeting, or null when the hulk has not moved since it was last asked, or has trodden on nobody.</returns>
    /// <remarks>
    ///     A family member who walks into a hulk that is standing still is safe until the hulk's next step. One in a brain's hold
    ///     cannot be stomped.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HULK</c>, the only robot whose collision check walks the family list,
    ///             and <c>HUMKIL</c> for the skull and the sound.
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>$0082</c>, after a step, and <c>$00F1</c>, after a shove. Each looks through the list once, and
    ///             <c>$D889</c> ends the look at the first one found.
    ///         </item>
    ///     </list>
    /// </remarks>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked for every hulk that moves: LINQ would make a delegate and an iterator on every call.")]
    internal HulkKilledFamilyMemberResult? GetFamilyMemberStomped(FamilyList familyList)
    {
        if (!_hasMovedSinceStompCheck)
            return null;

        _hasMovedSinceStompCheck = false;
        foreach (var familyMember in familyList)
            if (familyMember.IsGraspable() && _contactTestStrategy.Touches(this, familyMember))
                return new HulkKilledFamilyMemberResult(this, familyMember);

        return null;
    }

    /// <summary>
    ///     Where the hulk is heading for now: the player, a family member, or the spot off the corner of the playfield.
    /// </summary>
    internal IntVector2 GetTargetPosition()
    {
        return _getTargetPosition();
    }

    /// <summary>Puts the hulk at <paramref name="position" /> (test hook).</summary>
    /// <param name="position">Where to put the hulk's top-left corner.</param>
    /// <remarks>
    ///     It does not keep the hulk out of the wall, as a step or a knockback does: the caller chooses a place inside the
    ///     playfield. No game code calls it.
    /// </remarks>
    internal void MoveTo(IntVector2 position)
    {
        _position = position;
        _hasMovedSinceStompCheck = true;
    }

    /// <summary>
    ///     What the hulk does on its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. It takes a step.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     If the wall is in the way, it does not step and picks a new direction.
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        ShowWalkAnimationFrame();
        var stepArcadePixels = GetStepArcadePixels();
        AdvanceWalkCycle();
        if (!TryTakeStep(stepArcadePixels, playField))
        {
            TurnToNewDirection(playField);
            return;
        }

        TurnIfDue(playField);
    }

    /// <summary>Shows the walk animation frame of the step the hulk is on.</summary>
    private void ShowWalkAnimationFrame()
    {
        _animationFrameIndex = GetFrames(Direction)[_walkCycleIndex];
    }

    /// <summary>Gets how far the step the hulk is on goes, in arcade pixels. Steps up and down are all the same length.</summary>
    private int GetStepArcadePixels()
    {
        if (_isMovingHorizontally)
            return GetSidewaysStepArcadePixels(_walkCycleIndex);

        return VerticalStepArcadePixels;
    }

    /// <summary>Moves on to the next step of the walk's cycle.</summary>
    private void AdvanceWalkCycle()
    {
        _walkCycleIndex = (_walkCycleIndex + 1) % WalkPatternLength;
    }

    /// <summary>Takes a step the way the hulk is walking, unless the wall is in the way.</summary>
    /// <param name="stepArcadePixels">How far the step goes.</param>
    /// <param name="playField">The playfield, whose wall the hulk must not go into.</param>
    /// <returns>True when the step was taken.</returns>
    private bool TryTakeStep(int stepArcadePixels, PlayField playField)
    {
        var step = Direction.ToIntVector() * ScreenSize.ToPortPixelsFromArcadePixels(stepArcadePixels);
        var next = _position + step;
        var nextBounds = new Rectangle(next.X, next.Y, CollisionSize.Width, CollisionSize.Height);
        if (!WallLimits.IsClearOfWall(playField.PlayfieldWall.PlayfieldBounds, nextBounds))
            return false;

        _position = next;
        _hasMovedSinceStompCheck = true;
        return true;
    }

    /// <summary>Counts down one step towards the hulk's next turn, and turns it when the count runs out.</summary>
    /// <param name="playField">The playfield.</param>
    private void TurnIfDue(PlayField playField)
    {
        if (--_newDirectionStepsRemaining <= 0)
            TurnToNewDirection(playField);
    }

    /// <summary>Picks at random how many steps the hulk takes before its next turn.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULKND</c>.</item>
    ///         <item>Disassembly: <c>HULK_CHANGE_DIRECTION</c> (<c>$0106</c>).</item>
    ///     </list>
    /// </remarks>
    private int GetRandomNewDirectionSteps()
    {
        return _random.Next(NewDirectionStepsMin, NewDirectionStepsMaxExclusive);
    }

    /// <summary>
    ///     Picks which way the hulk walks. A hulk that is walking sideways picks left or right, and one that is walking up
    ///     and down picks up or down.
    /// </summary>
    /// <param name="playField">The playfield, whose walls are used when the spot is far outside them.</param>
    /// <remarks>
    ///     It picks the way that leads to a spot a random distance from its target.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HULKND</c>: <c>HND0</c> to <c>HNDX3</c> for sideways, <c>HNDY</c> to <c>HNDY2</c> for up and down.</item>
    ///         <item>
    ///             Disassembly: <c>HULK_MOVE_HORIZONTALLY</c> (<c>$0125</c>) and <c>MAKE_HULK_MOVE_VERTICALLY</c> (
    ///             <c>$0145</c>). The
    ///             random distance is up to 16 columns sideways, or up to 16 rows up or down, so a hulk close to its target
    ///             often turns
    ///             the wrong way.
    ///         </item>
    ///     </list>
    /// </remarks>
    private void PickDirection(PlayField playField)
    {
        var target = _getTargetPosition();
        var offsetFromTarget = _random.Next(TargetOffsetMin, TargetOffsetMaxExclusive);
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        if (_isMovingHorizontally)
        {
            Direction = GetSidewaysDirection(target.X + ScreenSize.ToPortPixelsFromColumns(offsetFromTarget), bounds);
            return;
        }

        Direction = GetUpOrDownDirection(target.Y + ScreenSize.ToPortPixelsFromArcadePixels(offsetFromTarget), bounds);
    }

    /// <summary>Gets whether the hulk goes left or right to reach a spot.</summary>
    /// <param name="destinationX">How far across the spot is. One far past the right wall counts as being at the left wall.</param>
    /// <param name="bounds">The inside of the wall.</param>
    /// <returns>Right when the spot is to the right of the hulk, or left.</returns>
    private Direction8 GetSidewaysDirection(int destinationX, Rectangle bounds)
    {
        if (destinationX > bounds.Right + ScreenSize.ToPortPixelsFromColumns(DestinationWrapColumnsPastRightWall))
            destinationX = bounds.X;

        return destinationX > _position.X ? Direction8.Right : Direction8.Left;
    }

    /// <summary>Gets whether the hulk goes up or down to reach a spot.</summary>
    /// <param name="destinationY">How far down the spot is. One far above the top wall counts as being at the bottom wall.</param>
    /// <param name="bounds">The inside of the wall.</param>
    /// <returns>Down when the spot is below the hulk, or up.</returns>
    private Direction8 GetUpOrDownDirection(int destinationY, Rectangle bounds)
    {
        if (destinationY < bounds.Y - ScreenSize.ToPortPixelsFromArcadePixels(DestinationWrapRowsAboveTopWall))
            destinationY = bounds.Bottom;

        return destinationY > _position.Y ? Direction8.Down : Direction8.Up;
    }

    /// <summary>
    ///     Picks the hulk's first direction, which is always left or right, and starts its walk from its first animation
    ///     frame.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    private void SetFirstDirection(PlayField playField)
    {
        _hasPickedFirstDirection = true;
        _isMovingHorizontally = true;
        PickDirection(playField);
        _animationFrameIndex = GetFrames(Direction)[0];
    }

    /// <summary>Turns the hulk. A hulk that was walking sideways now walks up or down, and the other way about.</summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     It also picks at random how many steps it takes before its next turn.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HULKND</c>/<c>HND10</c>. The walk starts again from its first
    ///             animation frame.
    ///         </item>
    ///         <item>Disassembly: <c>HULK_CHANGE_DIRECTION</c> (<c>$0106</c>).</item>
    ///     </list>
    /// </remarks>
    private void TurnToNewDirection(PlayField playField)
    {
        _newDirectionStepsRemaining = GetRandomNewDirectionSteps();
        _isMovingHorizontally = !_isMovingHorizontally;
        PickDirection(playField);
        _walkCycleIndex = 0;
        _animationFrameIndex = GetFrames(Direction)[0];
    }
}
