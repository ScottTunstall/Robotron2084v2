using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Brains;

/// <summary>
///     A brain is a robot that chases a family member and turns them into a <see cref="Prog" />>. It also shoots
///     cruise missiles at you.
/// </summary>
/// <seealso cref="PlayField" />
/// <seealso cref="FamilyMember" />
/// <remarks>
///     It acts on a <see cref="ArcadeFrameTimer">beat</see>.
///     <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     <see cref="_reprogramArcadeFrameTimer" /> times the steps of reprogramming a family member.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRB10.ASM</c>: <c>BRNSTV</c> (start the brains),
///             <c>BRAIN</c>/<c>BRNL</c>/<c>BRNL1</c> (each <see cref="ArcadeFrameTimer">beat</see>), <c>BMUT</c> (reprogram a family member), <c>BRNSHT</c>
///             (fire a cruise missile), <c>BRNKIL</c> (shot by a laser)
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c>: <c>INITIALISE_ALL_BRAINS</c> (<c>$1AF4</c>), <c>BRAIN_AI</c>
///             (<c>$1BEE</c>), <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>), <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c>
///             (<c>$1CC2</c>), <c>CREATE_CRUISE_MISSILE</c> (<c>$2006</c>), <c>BRAIN_COLLISION_HANDLER</c>
///             (<c>$1DD6</c>)
///         </item>
///     </list>
///     Sideways distances here are in columns
///     (two arcade pixels each) and up-and-down distances in rows (one arcade pixel each), as in the ROM; see
///     docs/glossary.md.
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Brain" />), <see cref="GameEventKind.FamilyMemberReprogrammed" /> when it finishes reprogramming a family member, and <see cref="GameEventKind.FamilyMemberKilled" /> when it lets go of one it was
///     reprogramming, to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Brain : IEntity, IExplodable, IRemovable, IWaveStartRobot, IRunsOff
{
    /// <summary>How far the brain moves sideways on each <see cref="ArcadeFrameTimer">beat</see>, in port pixels.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNL1</c>, a step of 1 column.</item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>).</item>
    ///     </list>
    /// </remarks>
    internal static readonly int StepXPixels = ScreenSize.ToPortPixelsFromColumns(1);

    /// <summary>How long the arcade's routine sleeps after the look that finds the game live, before the first <see cref="ArcadeFrameTimer">beat</see>.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRN0A</c>, <c>NAP 12,BRNL</c>.</item>
    ///         <item>Disassembly: <c>$1BD8</c> onwards.</item>
    ///     </list>
    /// </remarks>
    private const int FirstBeatNapArcadeFrames = 12;

    /// <summary>How long the arcade's routine sleeps between one look at whether the game is live and the next.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRAIN</c>, <c>BITA #$7F / BEQ BRN0A / NAP 4,BRAIN</c>.</item>
    ///         <item>Disassembly: <c>$1BD8</c>.</item>
    ///     </list>
    /// </remarks>
    private const int LivePollArcadeFrames = 4;

    /// <summary>How far to the right of the brain's top-left corner a new cruise missile appears, in columns.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, <c>ADDD #$0304</c>, the 3 columns.</item>
    ///         <item>Disassembly: <c>CREATE_CRUISE_MISSILE</c> (<c>$2006</c>).</item>
    ///     </list>
    /// </remarks>
    private const int MissileMuzzleXColumns = 3;

    /// <summary>How far below the brain's top-left corner a new cruise missile appears, in rows.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, <c>ADDD #$0304</c>, the 4 rows.</item>
    ///         <item>Disassembly: <c>CREATE_CRUISE_MISSILE</c> (<c>$2006</c>).</item>
    ///     </list>
    /// </remarks>
    private const int MissileMuzzleYRows = 4;

    /// <summary>The furthest from a side wall a brain starts, in columns, when it starts by one.</summary>
    /// <remarks>Disassembly: <c>$1B67</c>, <c>LDA #$10</c>.</remarks>
    private const int StartColumnsFromSideWall = 0x10;

    /// <summary>The furthest from the top or the bottom wall a brain starts, in rows, when it starts by one.</summary>
    /// <remarks>Disassembly: <c>$1B7E</c>, <c>LDA #$20</c>.</remarks>
    private const int StartRowsFromTopOrBottomWall = 0x20;

    /// <summary>The nearest to the bottom wall the top of the shaking victim may be, in rows, however tall it is.</summary>
    /// <remarks>Disassembly: <c>$1D3D</c>, <c>CMPB #$DC</c>, where the wall is drawn at <c>$EB</c>.</remarks>
    private const int ShakeRowsFromBottomWallMin = 0xEB - 0xDC;

    /// <summary>How many rows below the brain's top-left corner the victim stands while being reprogrammed.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BMUT1</c>, <c>ADDA #2</c> on the up-and-down position, 2 rows.</item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>) at <c>$1CEB</c>.</item>
    ///     </list>
    /// </remarks>
    private const int VictimDropRows = 2;

    /// <summary>The gap between the victim and the brain's left side when the victim stands on the brain's left, in columns.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BMUT00</c>, <c>SUBA #1</c> on the sideways position, 1 column.</item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>) at <c>$1CCD</c>.</item>
    ///     </list>
    /// </remarks>
    private const int VictimGapColumns = 1;

    /// <summary>
    ///     How far to the right of the brain's top-left corner the victim stands when they are put on the brain's right, in
    ///     columns.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BMUT10</c>, <c>ADDA #8</c> on the sideways position, 8 columns (16
    ///             arcade
    ///             pixels).
    ///         </item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>) at <c>$1CDC</c>.</item>
    ///     </list>
    /// </remarks>
    private const int VictimRightOffsetColumns = 8;

    /// <summary>How close to the right wall the victim may stand, in columns.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BMUT10</c>, <c>CMPA #XMAX-4</c> on the sideways position.</item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>) at <c>$1CDE</c>, where the wall is drawn at <c>$90</c>.</item>
    ///     </list>
    /// </remarks>
    private const int VictimRightWallMarginColumns = 0x90 - 0x8B;

    /// <summary>
    ///     How close sideways the brain gets to its target before it stops moving sideways, in columns. Up and down has no
    ///     such gap.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNL1</c>, <c>ADDA #2 / CMPA #4 / BLS</c> on the sideways position.</item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>) at <c>$1C11</c>.</item>
    ///     </list>
    /// </remarks>
    private const int ApproachDeadZoneColumns = 2;

    /// <summary>
    ///     How big the brain is, in port pixels. It is the size of the brain's sprite.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRDP1</c>, 7 bytes by 16 rows (14 by 16 arcade pixels).</item>
    ///         <item>Disassembly: the brain standing still, <c>$2159</c>.</item>
    ///     </list>
    /// </remarks>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.BrainCollisionSize.Height));

    /// <summary>How far the brain moves up or down on each <see cref="ArcadeFrameTimer">beat</see>, in port pixels.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNL1</c>, a step of 1 row.</item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>).</item>
    ///     </list>
    /// </remarks>
    private static readonly int StepYPixels = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>The order the brain's three walking animation frames are shown in: first, second, first, third.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNAL</c>, <c>BRNAR</c>, <c>BRNAD</c> and <c>BRNAU</c>,
    ///             each listing its animation frames as 1, 2, 1, 3.
    ///         </item>
    ///         <item>Disassembly: <c>BRAIN_ANIMATION_TABLES</c> (<c>$1CA2</c>).</item>
    ///     </list>
    /// </remarks>
    private static readonly int[] WalkCycle = { 0, 1, 0, 2 };

    /// <summary>How long the brain waits between steps: the time from one <see cref="ArcadeFrameTimer">beat</see> to the next.</summary>
    private readonly int _moveDelayArcadeFrames;

    /// <summary>
    ///     The longest wait, in <see cref="ArcadeFrameTimer">beats</see>, between cruise missiles.
    /// </summary>
    private readonly int _fireIntervalBeats;

    private readonly IGameEvents _gameEvents;
    private readonly Random _random;
    private readonly TextureSet _textureSet;

    private ArcadeFrameTimer _beatArcadeFrameTimer = new();

    /// <summary><see cref="ArcadeFrameTimer">Beats</see> left before the brain fires its next cruise missile.</summary>
    private int _fireBeatsRemaining;

    /// <summary>True when the brain got close enough to its target to catch them on its last beat.</summary>
    private bool _hasReachedTarget;

    private IntVector2 _position;

    /// <summary>How the brain runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>Says when it is time for the next reprogramming step.</summary>
    private ArcadeFrameTimer _reprogramArcadeFrameTimer = new();

    /// <summary>True when the next reprogramming step moves the family member down, false when it moves them back up.</summary>
    private bool _reprogramMovingDown;

    /// <summary>Steps left before the reprogramming is finished.</summary>
    private int _reprogramRedrawsRemaining;

    /// <summary>Which place in the family list the brain is chasing.</summary>
    private int _targetSlot;

    /// <summary>
    ///     The family member being reprogrammed right now, or, in a two-player simultaneous game, the player (port only,
    ///     notes §158), or null.
    /// </summary>
    private IBrainVictim? _victim;

    /// <summary>Where the victim stands, up and down, while being reprogrammed.</summary>
    private int _victimRestingY;

    /// <summary>Where the brain is in its four-step walking pattern, from 0 to 3.</summary>
    private int _walkCycleIndex;

    /// <summary>Which walk the brain is showing. A new brain shows the one for walking down.</summary>
    private WalkSequence _walkSequence = WalkSequence.Down;

    /// <summary>Makes a brain. It takes its first step on its first <see cref="ArcadeFrameTimer">beat</see>.</summary>
    /// <param name="entityParams">
    ///     What the brain shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick the waits between missiles and the shaking during reprogramming.
    /// </param>
    /// <param name="position">Where the brain's top-left corner is.</param>
    /// <param name="settings">What this wave sets for its brains: how long they wait between beats, and how often they fire a cruise missile.</param>
    /// <param name="targetFamilySlot">Which place in the family list the brain chases at the start.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNSTV</c> (the wait is <c>BSHTIM</c> through
    ///             <c>RMAX</c>, the target comes from <c>GETHTG</c>).
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>INITIALISE_ALL_BRAINS</c> (<c>$1AF4</c>) and
    ///             <c>FIND_NEAREST_FAMILY_MEMBER_TO_PROG</c> (<c>$1B95</c>). The ROM picks the nearest place in the family
    ///             list as each brain is made, before the family is on the field, which is why every brain in the arcade
    ///             chases Mikey (notes §18.8).
    ///         </item>
    ///     </list>
    /// </remarks>
    public Brain(
        EntityParams entityParams,
        IntVector2 position,
        BrainWaveParams settings,
        int targetFamilySlot)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _random = entityParams.Random;
        _fireIntervalBeats = settings.FireIntervalBeats;
        _targetSlot = targetFamilySlot;
        _moveDelayArcadeFrames = settings.MoveDelayArcadeFrames;
        _fireBeatsRemaining = ArcadeRandom.PickUpTo(entityParams.Random, settings.FireIntervalBeats);
    }

    /// <summary>Alive until it is killed, then dead at once. The brain has no death animation of its own.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the brain's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>OBJX</c> and <c>OBJY</c>.</item>
    ///         <item>Disassembly: no address in the disassembly (names of the original source only); the object's blitter destination is at offsets <c>$04</c> and <c>$05</c> of the object.</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>How many steps a walk's cycle has before it starts again.</summary>
    internal static int WalkCycleLength => WalkCycle.Length;

    /// <summary>The family member this brain is chasing, or null when it is chasing the player.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNL0</c>, the object the brain's <c>PD2</c> pointer
    ///             leads to. It is null until the first <see cref="ArcadeFrameTimer">beat</see>, because the ROM works the target out inside the
    ///             <see cref="ArcadeFrameTimer">beat</see> (notes §18.8).
    ///         </item>
    ///         <item>Disassembly: <c>BRAIN_AI</c> (<c>$1BEE</c>).</item>
    ///     </list>
    /// </remarks>
    internal FamilyMember? TargetFamilyMember { get; private set; }

    /// <summary>Which place in the family list this brain is chasing.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PD2</c>, the brain's target.</item>
    ///         <item>Disassembly: the brain's target field at offset <c>$09</c> of its process (<c>$1BEE</c>).</item>
    ///     </list>
    /// </remarks>
    internal int TargetFamilySlot => _targetSlot;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see> of the brain. When a <see cref="ArcadeFrameTimer">beat</see> is due it chases its target, takes a step, changes its animation frame
    ///     and counts down to its next missile.
    /// </summary>
    /// <param name="gameTime">Not used. The brain counts in <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>, not in seconds.</param>
    /// <param name="playField">The playfield the brain is on.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRAIN</c>, <c>BRNL</c> and <c>BRNL1</c></item>
    ///         <item>Disassembly: <c>BRAIN_AI</c> (<c>$1BEE</c>) and <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>)</item>
    ///     </list>
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        if (playField.RobotsFrozen())
            return;

        if (_victim is { } victim)
        {
            TakeReprogramStepIfDue(playField, victim);
            return;
        }

        if (_beatArcadeFrameTimer.Tick(_moveDelayArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>Draws the brain. While it is reprogramming, it is drawn on top of a solid block of colour.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNON</c>.</item>
    ///         <item>Disassembly: <c>DRAW_BRAIN_IN_PROGGING_STATE</c> (<c>$1DAF</c>).</item>
    ///     </list>
    /// </remarks>
    /// <param name="spriteBatch">What the brain is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        if (IsReprogramming())
            _textureSet.BlitterDraw.DrawSolidRectangle(spriteBatch, GetBounds(),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ReprogramTuning.ShapePaletteIndex));

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>
    ///     Sets the time of the brain's first <see cref="ArcadeFrameTimer">beat</see>, on the <see cref="ArcadeClock.PortTicksPerSecond">tick</see> the game goes live. The <see cref="ArcadeFrameTimer">beat</see> timer is set so that it
    ///     comes due when that time has gone by.
    /// </summary>
    /// <param name="playField">The playfield, which works out how long the wait is.</param>
    public void BeginPlay(PlayField playField)
    {
        _beatArcadeFrameTimer = playField.WaveStartPhase.CreateFirstBeatTimer(LivePollArcadeFrames, FirstBeatNapArcadeFrames, _moveDelayArcadeFrames);
    }

    /// <summary>The box the brain takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>The animation frame the brain is showing now. The explosion copies this when the brain is shot.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.BrainAnimationFrameTextures[GetWalkAnimationFrameIndex()];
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

    /// <summary>True while this brain is turning a family member into a prog.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BMUT</c> to <c>BMUT4</c>.</item>
    ///         <item>
    ///             Disassembly: the "progging" flag at <c>$9895</c> (<c>brain_progging_flag</c>) and
    ///             <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>).
    ///         </item>
    ///     </list>
    /// </remarks>
    public bool IsReprogramming()
    {
        return _victim is not null;
    }

    /// <summary>Takes the brain off the field at once.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNKIL</c> (the explosion is <c>HVEXST</c>, the score
    ///             <c>$0150</c> and the sound <c>BKSND</c>)
    ///         </item>
    ///         <item>Disassembly: <c>BRAIN_COLLISION_HANDLER</c> (<c>$1DD6</c>)</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Brain));
    }

    /// <inheritdoc />
    public void Face(Direction8 way)
    {
        _walkSequence = GetWalkSequence(way.ToIntVector());
        _walkCycleIndex = 0;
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
        if (_runOff.IsNextFrameDue())
            _walkCycleIndex = (_walkCycleIndex + 1) % WalkCycle.Length;
    }

    /// <summary>
    ///     Works out which animation frame a walk shows at a step of its cycle, as a place in
    ///     <see cref="TextureSet.BrainAnimationFrameTextures" />.
    /// </summary>
    /// <param name="walkSequence">The walk.</param>
    /// <param name="walkCycleIndex">The step of the walk's cycle, from 0 to <see cref="WalkCycleLength" /> less 1.</param>
    /// <returns>The place of the animation frame, counting from 0.</returns>
    internal static int GetWalkAnimationFrameIndex(WalkSequence walkSequence, int walkCycleIndex)
    {
        return ((int)walkSequence * 3) + WalkCycle[walkCycleIndex];
    }

    /// <summary>Gets the walk that matches a step. Left and right win over up and down.</summary>
    /// <param name="step">The step the brain tried to take.</param>
    /// <returns>The walk for the way the step goes.</returns>
    internal static WalkSequence GetWalkSequence(IntVector2 step)
    {
        var isMovingSideways = step.X != 0;
        if (isMovingSideways)
        {
            var isMovingRight = step.X > 0;
            if (isMovingRight)
                return WalkSequence.Right;

            return WalkSequence.Left;
        }

        var isMovingUp = step.Y < 0;
        if (isMovingUp)
            return WalkSequence.Up;

        return WalkSequence.Down;
    }

    /// <summary>
    ///     Starts turning a family member, or a player (port only, notes §158), into a prog. The victim is moved next to the
    ///     brain and the reprogramming animation begins.
    /// </summary>
    /// <param name="victim">The family member or player being reprogrammed. They are out of play until the animation ends.</param>
    /// <param name="playfieldBounds">The inside of the playfield wall, so that the victim is put inside it.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BMUT</c>, <c>BMUT00</c>, <c>BMUT10</c> and <c>BMUT1</c>;
    ///             the test that the brain is close enough is the end of <c>BRNL1</c>
    ///         </item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>)</item>
    ///     </list>
    /// </remarks>
    internal void BeginReprogramming(IBrainVictim victim, Rectangle playfieldBounds)
    {
        _victim = victim;
        victim.BeginReprogramming();
        _reprogramRedrawsRemaining = ReprogramTuning.Iterations * ReprogramTuning.RedrawsPerIteration;
        _reprogramMovingDown = true;
        _reprogramArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ReprogramTuning.StepIntervalArcadeFrames);

        // The victim goes on the side of the brain they are on already, or on the other side if there is no room there.
        var xOnLeft = _position.X - victim.GetBounds().Width - ScreenSize.ToPortPixelsFromColumns(VictimGapColumns);
        var xOnRight = _position.X + ScreenSize.ToPortPixelsFromColumns(VictimRightOffsetColumns);
        var isRoomOnLeft = xOnLeft >= playfieldBounds.X;
        var isRoomOnRight = xOnRight < playfieldBounds.Right - ScreenSize.ToPortPixelsFromColumns(VictimRightWallMarginColumns);
        var isVictimOnRight = GetColumnsFrom(_position, victim.GetBounds()) > 0;
        var goesOnRight = isVictimOnRight ? isRoomOnRight : !isRoomOnLeft;
        var x = goesOnRight ? xOnRight : xOnLeft;
        var walkSequence = goesOnRight ? WalkSequence.Right : WalkSequence.Left;

        _walkSequence = walkSequence;
        _walkCycleIndex = 0;

        _victimRestingY = _position.Y + ScreenSize.ToPortPixelsFromArcadePixels(VictimDropRows);
        victim.MoveTo(new IntVector2(x, _victimRestingY));
    }

    /// <summary>Finds the family member the brain has caught: the one it is chasing, if its last beat brought it close enough.</summary>
    /// <returns>The family member, or null when the brain cannot catch anyone.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c>, the end of <c>BRNL1</c> (<c>ADDB #3 / CMPB #$6 / BHI</c>
    ///             then <c>ADDA #3 / CMPA #6 / BLS BMUT</c>)
    ///         </item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>) from <c>$1C48</c> to <c>$1C56</c></item>
    ///     </list>
    ///     The check compares the two top-left corners, not the sprites. Only the family member the brain is chasing
    ///     can be caught. This method only answers the question. It does not start the reprogramming (see
    ///     <see cref="BeginReprogramming" />).
    ///     <para>
    ///         An arcade bug, kept on purpose: do not fix it (notes §170). A brain on the bottom wall cannot catch a Mikey
    ///         who is there too. He is 5 rows shorter than the brain, so their top-left corners cannot come within 3 rows.
    ///     </para>
    /// </remarks>
    internal FamilyMember? GetCatchableTarget()
    {
        if (!this.IsAlive() || IsReprogramming())
            return null;

        if (TargetFamilyMember is not { } familyMember || !familyMember.IsGraspable())
            return null;

        return _hasReachedTarget ? familyMember : null;
    }

    /// <summary>The family member or player being reprogrammed, or null if the brain is not reprogramming anyone.</summary>
    internal IBrainVictim? GetVictim()
    {
        return _victim;
    }

    /// <summary>
    ///     Which of the brain's animation frames is showing, counting from 0 in
    ///     <see cref="TextureSet.BrainAnimationFrameTextures" />.
    /// </summary>
    internal int GetWalkAnimationFrameIndex()
    {
        return GetWalkAnimationFrameIndex(_walkSequence, _walkCycleIndex);
    }

    /// <summary>
    ///     Lets go of the family member or player being reprogrammed, if there is one. They are then lost. Only a family
    ///     member is announced as killed.
    /// </summary>
    /// <remarks>
    ///     Use <see cref="GetVictim" /> first if you need to know who it was.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNKIL</c>, the <c>BRNK2</c> branch for a brain shot
    ///             while reprogramming.
    ///         </item>
    ///         <item>Disassembly: <c>BRAIN_COLLISION_HANDLER</c> (<c>$1DD6</c>).</item>
    ///     </list>
    /// </remarks>
    internal void ReleaseVictim()
    {
        var victim = _victim;
        _victim = null;
        if (victim is null)
            return;

        victim.FinishReprogramming();
        if (victim is FamilyMember)
            _gameEvents.Raise(new GameEvent(GameEventKind.FamilyMemberKilled, victim.Position));
    }

    /// <summary>Gives the brain a new place in the family list to chase.</summary>
    /// <param name="targetFamilySlot">The place to chase from now on.</param>
    /// <remarks>
    ///     This is not in the arcade game. It lets the brain pick its target again once the family is on the field.
    /// </remarks>
    internal void Retarget(int targetFamilySlot)
    {
        _targetSlot = targetFamilySlot;
    }

    /// <summary>Gets how many whole columns to the right of a position a box's left side is. It is negative when the box is to the left.</summary>
    /// <param name="position">The position.</param>
    /// <param name="box">The box.</param>
    private static int GetColumnsFrom(IntVector2 position, Rectangle box)
    {
        return ScreenSize.ToWholeColumns(box.X) - ScreenSize.ToWholeColumns(position.X);
    }

    /// <summary>Picks where a brain starts a wave: near one of the four walls.</summary>
    /// <param name="playfieldBounds">The inside of the playfield wall.</param>
    /// <param name="spawnPlacement">Picks the place along the wall and the distance from it.</param>
    /// <param name="random">Picks which wall.</param>
    /// <remarks>
    ///     The arcade does not keep it away from the player, or from anything else.
    ///     Disassembly: <c>SET_BRAIN_INITIAL_POSITION</c> (<c>$1B57</c>).
    /// </remarks>
    internal static IntVector2 GetStartPosition(Rectangle playfieldBounds, SpawnPlacement spawnPlacement, Random random)
    {
        var position = spawnPlacement.PickRandomPosition(CollisionSizes.BrainCollisionSize);
        var isBySideWall = random.Next(2) == 0;
        var isByLeftOrTopWall = random.Next(2) == 0;
        if (isBySideWall)
        {
            var distance = ScreenSize.ToPortPixelsFromColumns(spawnPlacement.PickRandomPart(StartColumnsFromSideWall) + 1);
            if (isByLeftOrTopWall)
                return position with { X = playfieldBounds.X + distance };

            return position with { X = playfieldBounds.Right - ScreenSize.ToPortPixelsFromColumns(1) - CollisionSize.Width - distance };
        }

        var rowsDistance = ScreenSize.ToPortPixelsFromArcadePixels(spawnPlacement.PickRandomPart(StartRowsFromTopOrBottomWall) + 1);
        if (isByLeftOrTopWall)
            return position with { Y = playfieldBounds.Y + rowsDistance };

        return position with { Y = playfieldBounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(1) - CollisionSize.Height - rowsDistance };
    }

    /// <summary>
    ///     What the brain does on its <see cref="ArcadeFrameTimer">beat</see>. It picks who to chase, takes a step towards them, and fires a cruise missile
    ///     if it is time to.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    private void ActOnBeat(PlayField playField)
    {
        UpdateTargetSlot(playField);
        TargetFamilyMember = GetTarget(playField);
        var step = GetStepTowardTarget(TargetFamilyMember?.Position ?? playField.PlayfieldPlayers.GetNearestPlayerPosition(_position));
        TakeStep(playField, step);

        // A brain that has reached its target starts on them at once. It does not turn, and its wait to fire does not count down.
        _hasReachedTarget = TargetFamilyMember is { } familyMember && IsWithinReach(familyMember);
        if (_hasReachedTarget)
            return;

        AdvanceWalkAnimation(step);

        if (--_fireBeatsRemaining <= 0)
            FireIfPossible(playField);
    }

    /// <summary>
    ///     Moves the brain on to its next walking animation frame. If it has turned to face a new way, the walking starts
    ///     again from the first animation frame.
    /// </summary>
    /// <param name="step">The step the brain tried to take this <see cref="ArcadeFrameTimer">beat</see>.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRN5</c> to <c>BRNSD1</c> (<c>BRNDIR</c> and
    ///             <c>BRNSD</c>).
    ///         </item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>), from <c>$1C58</c> to <c>$1C8F</c>.</item>
    ///     </list>
    /// </remarks>
    private void AdvanceWalkAnimation(IntVector2 step)
    {
        var nextWalkSequence = GetWalkSequence(step);

        if (nextWalkSequence == _walkSequence)
        {
            _walkCycleIndex = (_walkCycleIndex + 1) % WalkCycle.Length;
        }
        else
        {
            _walkSequence = nextWalkSequence;
            _walkCycleIndex = 0;
        }
    }

    /// <summary>Fires a cruise missile if there is room for one, then picks how long to wait for the next.</summary>
    /// <param name="playField">The playfield, which says whether there is room and makes the missile.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BRNSHT</c> (at most 8 missiles; the wait is picked first,
    ///             even when no missile is made)
    ///         </item>
    ///         <item>Disassembly: <c>CREATE_CRUISE_MISSILE</c> (<c>$2006</c>)</item>
    ///     </list>
    /// </remarks>
    private void FireIfPossible(PlayField playField)
    {
        if (playField.MidWaveSpawners.CruiseMissileSpawner.CanSpawn())
            playField.MidWaveSpawners.CruiseMissileSpawner.Spawn(_position + new IntVector2(
                ScreenSize.ToPortPixelsFromColumns(MissileMuzzleXColumns),
                ScreenSize.ToPortPixelsFromArcadePixels(MissileMuzzleYRows)));

        _fireBeatsRemaining = ArcadeRandom.PickUpTo(_random, _fireIntervalBeats);
    }

    /// <summary>Works out the small step the brain takes towards the target.</summary>
    /// <param name="target">The place the brain is heading for: its family member, or the player.</param>
    /// <returns>The step the brain tries to take, even if a wall would stop it. The brain turns to face this step.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNL1</c> to <c>BRN40</c></item>
    ///         <item>Disassembly: <c>ANIMATE_BRAIN</c> (<c>$1C0F</c>)</item>
    ///     </list>
    ///     Sideways, the brain stops moving once it is close enough. Up and down, it always
    ///     moves, and goes down when the target is level with it.
    /// </remarks>
    private IntVector2 GetStepTowardTarget(IntVector2 target)
    {
        var columnsToGo = ScreenSize.ToWholeColumns(target.X) - ScreenSize.ToWholeColumns(_position.X);
        var dx = 0;
        if (Math.Abs(columnsToGo) > ApproachDeadZoneColumns)
            dx = Math.Sign(columnsToGo) * StepXPixels;

        var dy = -StepYPixels;
        var isTargetBelowOrLevel = target.Y >= _position.Y;
        if (isTargetBelowOrLevel)
            dy = StepYPixels;

        return new IntVector2(dx, dy);
    }

    /// <summary>Says whether a family member is close enough to be caught. The two top-left corners are compared.</summary>
    /// <param name="familyMember">The family member the brain is chasing.</param>
    /// <remarks>Disassembly: <c>$1C48</c> to <c>$1C56</c>. It is only asked on the brain's <see cref="ArcadeFrameTimer">beat</see>.</remarks>
    private bool IsWithinReach(FamilyMember familyMember)
    {
        var rows = ScreenSize.ToWholeRows(familyMember.Position.Y) - ScreenSize.ToWholeRows(_position.Y);
        return Math.Abs(GetColumnsFrom(_position, familyMember.GetBounds())) <= ReprogramTuning.CatchReachColumns
               && Math.Abs(rows) <= ReprogramTuning.CatchReachRows;
    }

    /// <summary>The family member the brain is chasing, or null if the brain is chasing the player.</summary>
    /// <param name="playField">The playfield, which keeps the family list.</param>
    private FamilyMember? GetTarget(PlayField playField)
    {
        return playField.PlayfieldEntities.FamilyList.GetMemberInSlot(_targetSlot);
    }

    /// <summary>Does a step of the reprogramming when it is time for one.</summary>
    /// <param name="playField">The playfield the brain is on.</param>
    /// <param name="victim">The family member or player being reprogrammed.</param>
    private void TakeReprogramStepIfDue(PlayField playField, IBrainVictim victim)
    {
        if (_reprogramArcadeFrameTimer.Tick(ReprogramTuning.StepIntervalArcadeFrames))
            TakeReprogramStep(playField, victim);
    }

    /// <summary>
    ///     Does one step of the reprogramming. The victim is shaken a little way down, then a little way back up, until the
    ///     steps run out and a prog appears. Only a family member is announced as reprogrammed.
    /// </summary>
    /// <param name="playField">The playfield the brain is on.</param>
    /// <param name="victim">The family member or player being reprogrammed.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BMUTL</c> to <c>BMUT4</c> (20 rounds of a move down then
    ///             a move up, a random 0 to 7 rows each; <c>PROGST</c> at the end)
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>DRAW_PROG_STARTING_TO_SHAKE</c> (<c>$1D37</c>) and <c>CREATE_PROG</c>
    ///             (<c>$1E19</c>)
    ///         </item>
    ///     </list>
    ///     Each shake is measured from the victim's resting place, as in the ROM, so the shakes never drift.
    /// </remarks>
    private void TakeReprogramStep(PlayField playField, IBrainVictim victim)
    {
        if (_reprogramRedrawsRemaining <= 0)
        {
            FinishReprogrammingVictim(playField, victim);
            return;
        }

        _reprogramRedrawsRemaining--;
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var jitter = ScreenSize.ToPortPixelsFromArcadePixels(_random.Next(ReprogramTuning.JitterPixels));
        var y = Math.Max(_victimRestingY - jitter, bounds.Y);
        if (_reprogramMovingDown)
            y = Math.Min(_victimRestingY + jitter, bounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(ShakeRowsFromBottomWallMin));

        victim.MoveTo(new IntVector2(victim.Position.X, y));

        if (_reprogramMovingDown)
            playField.PlaySoundFrom(SoundTables.Programming, victim.GetBounds());

        _reprogramMovingDown = !_reprogramMovingDown;
    }

    /// <summary>
    ///     Turns the victim into a prog, once the shaking has gone on long enough. The brain then looks for someone else, and
    ///     has a <see cref="ArcadeFrameTimer">beat</see> at once.
    /// </summary>
    /// <param name="playField">The playfield the brain is on.</param>
    /// <param name="victim">The family member or player being reprogrammed.</param>
    /// <remarks>Disassembly: <c>$1D7E</c> to <c>$1DAC</c>, which ends with <c>JMP $1BEE</c>.</remarks>
    private void FinishReprogrammingVictim(PlayField playField, IBrainVictim victim)
    {
        playField.PlaySoundFrom(SoundTables.FamilyMemberProgFinalConversion, victim.GetBounds());
        victim.FinishReprogramming();
        if (victim is FamilyMember)
            _gameEvents.Raise(new GameEvent(GameEventKind.FamilyMemberReprogrammed, victim.Position));
        playField.MidWaveSpawners.ProgSpawner.Spawn(victim);
        _victim = null;
        _beatArcadeFrameTimer = new ArcadeFrameTimer();
        ActOnBeat(playField);
    }

    /// <summary>Takes a step, as long as the step stays inside the playfield.</summary>
    /// <param name="playField">The playfield, whose walls the brain must stay inside.</param>
    /// <param name="step">The step to take (see <see cref="GetStepTowardTarget" />).</param>
    /// <remarks>
    ///     Disassembly: <c>$1C2F</c> to <c>$1C3C</c>. When either half of the step would leave the playfield, neither half is
    ///     taken. So a brain on the bottom wall, whose target is level with it or lower, stands still until the target goes up.
    /// </remarks>
    private void TakeStep(PlayField playField, IntVector2 step)
    {
        var next = _position + step;
        if (WallLimits.IsClearOfWall(playField.PlayfieldWall.PlayfieldBounds,
                new Rectangle(next.X, next.Y, CollisionSize.Width, CollisionSize.Height)))
            _position = next;
    }

    /// <summary>
    ///     Moves the brain on to the nearest family member to chase, if the family member it was chasing is gone and
    ///     another is still on the field.
    /// </summary>
    /// <param name="playField">The playfield, which keeps the family list.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNL0</c> and <c>GETHTG</c></item>
    ///         <item>
    ///             Disassembly: <c>BRAIN_AI</c> (<c>$1BEE</c>) and <c>FIND_NEAREST_FAMILY_MEMBER_TO_PROG</c>
    ///             (<c>$1B95</c>)
    ///         </item>
    ///     </list>
    ///     If the place the brain was chasing is empty, the brain chases the player. But if any family member is still
    ///     on the field, it picks the nearest one at once.
    /// </remarks>
    private void UpdateTargetSlot(PlayField playField)
    {
        if (playField.PlayfieldEntities.FamilyList.GetMemberInSlot(_targetSlot) is not null)
            return;

        if (!playField.PlayfieldEntities.FamilyList.AnyAvailable())
            return;

        _targetSlot = playField.PlayfieldEntities.FamilyList.GetNearestSlot(_position);
    }
}
