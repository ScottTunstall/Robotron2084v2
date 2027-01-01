using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Progs;

/// <summary>
///     A prog is a family member that a brain has caught and turned into an enemy. It looks like the family member it
///     used to be, but now it hunts the player. In a two-player simultaneous game a brain can turn a player into one too
///     (port only, notes §158): it looks like that player, and hunts the other one.
/// </summary>
/// <seealso cref="FamilyMember" />
/// <seealso cref="StripEffect" />
/// <remarks>
///     It acts on a <see cref="ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRB10.ASM</c>, routine <c>PROG</c> (with
///             <c>PROGST</c>/<c>GPOFF</c>/<c>GPDIR</c>/<c>PRGKIL</c>)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$1EAB</c> (<c>ANIMATE_PROG</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Prog" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Prog : IEntity, IExplodable, IRemovable, IRunsOff
{
    /// <summary>How long one <see cref="ArcadeFrameTimer">beat</see> lasts.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PROG</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    ///     The arcade runs the prog's routine this often.
    /// </remarks>
    internal const int BeatIntervalArcadeFrames = 3;

    /// <summary>
    ///     How far a prog goes on a step to the left or right, in columns. It is the same distance on the screen as a
    ///     step up or down.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>GPOFF</c>. The table of sideways steps moves 2 columns at a time,
    ///             and a column is 2 arcade pixels wide.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    internal const int StepXColumns = 2;

    /// <summary>
    ///     The range of the random number that decides whether a prog goes sideways or up and down. Each is picked half the
    ///     time.
    /// </summary>
    private const int AxisFlipSides = 2;

    /// <summary>The nearest to the right wall, in columns, that the top-left corner of a prog's explosion may be.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PRGKIL</c>, <c>LDA #XMAX-5 / CMPA OBJX,X</c> ("CHECK YOUR LIMITS").</item>
    ///         <item>Disassembly: <c>$1F45</c>, <c>LDA #$8A / CMPA $0004,X</c>. The right wall is drawn at column <c>$90</c>.</item>
    ///     </list>
    /// </remarks>
    private const int ExplosionColumnsFromRightWallMin = 0x90 - 0x8A;

    /// <summary>The nearest to the bottom wall, in rows, that the top-left corner of a prog's explosion may be.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PRGKIL</c>, <c>LDA #YMAX-15 / CMPA OBJY,X</c>.</item>
    ///         <item>Disassembly: <c>$1F4D</c>, <c>LDA #$DB / CMPA $0005,X</c>. The bottom wall is drawn at row <c>$EB</c>.</item>
    ///     </list>
    /// </remarks>
    private const int ExplosionRowsFromBottomWallMin = 0xEB - 0xDB;

    /// <summary>
    ///     A prog heads for a spot a little to the left or right of the player. This, with <see cref="OffsetXRandomMax" />, sets how far
    ///     off it can be, in steps of <see cref="OffsetXStepColumns" />.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>GPOFF</c>, which gives up to 28 columns left or right of the player,
    ///             in steps of 4.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private const int OffsetXHalfRange = 8;

    /// <summary>The biggest random number behind a prog's sideways offset. The smallest is one.</summary>
    private const int OffsetXRandomMax = 15;

    /// <summary>The size of one step of a prog's sideways offset, in columns.</summary>
    private const int OffsetXStepColumns = 4;

    /// <summary>
    ///     A prog heads for a spot a little above or below the player. This, with <see cref="OffsetYSteps" />, sets how far off it can
    ///     be, in steps of <see cref="OffsetYStepRows" />.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>GPOFF</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private const int OffsetYCentre = 19;

    /// <summary>The size of one step of a prog's up-and-down offset, in rows.</summary>
    private const int OffsetYStepRows = 2;

    /// <summary>The biggest random number behind a prog's up-and-down offset. The smallest is one.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>GPOFF</c>, which works it out from a random number from 1 to 18.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private const int OffsetYSteps = 18;

    /// <summary>
    ///     How often a prog picks a new direction: about one <see cref="ArcadeFrameTimer">beat</see> in
    ///     ten.
    /// </summary>
    private const int ReDirectionThreshold256 = 0xE4;

    /// <summary>
    ///     The cut-off for how often a prog picks again how far off the player the spot it heads for is. The higher it is,
    ///     the less often it happens.
    /// </summary>
    private const int ReOffsetThreshold256 = 0xF8;

    /// <summary>How far a prog goes on a step up or down, in rows.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>GPOFF</c>, the table of up and down steps.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private const int StepYRows = 4;

    /// <summary>
    ///     The range of the random numbers that decide how often a prog picks a new direction or a new offset: from 0 up to
    ///     one less than this.
    /// </summary>
    private const int ThresholdRandomRange = 256;

    /// <summary>
    ///     How far past the right wall, in columns, the spot a prog heads for can be before it wraps round to the left wall.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>GPDIR</c>, which moves a spot that is this far past one wall to
    ///             the opposite wall.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private const int WrapMarginXColumns = 0xBF - 0x90;

    /// <summary>
    ///     How far below the bottom wall, in rows, the spot a prog heads for can be before it wraps round to the top wall.
    /// </summary>
    private const int WrapMarginYRows = 0xFC - 0xEB;

    // The order the walk animation frames are shown in. Family members walk in the same order.
    private static readonly int[] WalkCycle = { 0, 1, 0, 2 };

    /// <summary>Times the prog's beats. The first is due at once.</summary>
    /// <remarks>Disassembly: <c>$D26F</c>, <c>LDA #$01</c>, the delay every new task starts with.</remarks>
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = ArcadeFrameTimer.CreateDue(BeatIntervalArcadeFrames);

    private readonly (int Width, int Height) _collisionSize;

    private readonly IGameEvents _gameEvents;

    /// <summary>Gets the walk animation frames of the family member or player the prog used to be.</summary>
    private readonly Func<IReadOnlyList<Texture2D>> _getAnimationFrames;

    /// <summary>The ghosts the prog has left behind it, newest first (see <see cref="ProgGhost" />).</summary>
    private readonly List<ProgGhost> _ghosts = [];

    private readonly Random _random;
    private readonly TextureSet _textureSet;

    // The way the prog is walking: up, down, left or right.
    private Direction8 _direction = Direction8.Down;

    /// <summary>Which walk animation frame is showing. It does not change until the next beat, even when the prog turns.</summary>
    private int _animationFrameIndex = GetWalkAnimationFrameIndex(WalkSequence.Down, 0);

    /// <summary>True once the prog has picked its first direction, which it does as it is made.</summary>
    /// <remarks>Disassembly: <c>$1E4D</c>.</remarks>
    private bool _hasPickedFirstDirection;

    // How far to the left or right of the Player the spot is that the prog heads for, in columns.
    private int _offsetX;

    // How far above or below the Player the spot is that the prog heads for, in rows.
    private int _offsetY;

    /// <summary>
    ///     The inside of the wall as it was on the last update, for keeping the explosion clear of the right and bottom
    ///     walls.
    /// </summary>
    private Rectangle? _playfieldBounds;

    private IntVector2 _position;

    /// <summary>How the prog runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    // Which place in WalkCycle the prog has reached.
    private int _walkCycleIndex;

    /// <summary>Makes a prog where the family member was. It has that family member's animation frames and size.</summary>
    /// <param name="entityParams">
    ///     What the prog shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick how far off the player the spot it heads for is, and when it turns.
    /// </param>
    /// <param name="position">Where the prog's top-left corner is.</param>
    /// <param name="kind">Which family member it used to be. This decides its animation frames and its size.</param>
    public Prog(
        EntityParams entityParams,
        IntVector2 position,
        FamilyMemberKind kind)
        : this(entityParams, position, () => kind.GetAnimationFrames(entityParams.TextureSet), kind.GetArcadeCollisionSize())
    {
        Kind = kind;
    }

    /// <summary>
    ///     Makes a prog where a player was (port only, notes §158). It has that player's animation frames and size, and goes
    ///     for the other player.
    /// </summary>
    /// <param name="entityParams">What the prog shares with the rest of the game.</param>
    /// <param name="position">Where the prog's top-left corner is.</param>
    /// <param name="formerPlayer">The player it used to be.</param>
    internal Prog(EntityParams entityParams, IntVector2 position, Player formerPlayer)
        : this(entityParams, position, formerPlayer.GetAnimationFrames, CollisionSizes.PlayerCollisionSize)
    {
        FormerPlayer = formerPlayer;
    }

    /// <summary>Makes a prog with the look of whatever it used to be.</summary>
    /// <param name="entityParams">What the prog shares with the rest of the game.</param>
    /// <param name="position">Where the prog's top-left corner is.</param>
    /// <param name="getAnimationFrames">Gets the walk animation frames of what it used to be.</param>
    /// <param name="arcadeCollisionSize">The size of what it used to be, in arcade pixels.</param>
    private Prog(EntityParams entityParams, IntVector2 position, Func<IReadOnlyList<Texture2D>> getAnimationFrames,
        (int Width, int Height) arcadeCollisionSize)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _getAnimationFrames = getAnimationFrames;
        _random = entityParams.Random;
        _collisionSize = (
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeCollisionSize.Height));
        SetRandomOffsets(); // A new prog picks at once how far off the Player the spot is that it heads for (ROM: PROGST calls GPOFF).
    }

    /// <summary>The player this prog used to be, or null for a prog that was a family member (port only, notes §158).</summary>
    public Player? FormerPlayer { get; }

    /// <summary>Which family member this prog used to be, or null for a prog that was a player.</summary>
    public FamilyMemberKind? Kind { get; }

    /// <summary>Alive until it is shot. It is never Dying, because it is blown apart at once (see <see cref="Kill" />).</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the prog's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>How many steps a walk's cycle has before it starts again.</summary>
    internal static int WalkCycleLength => WalkCycle.Length;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. On a <see cref="ArcadeFrameTimer">beat</see> the prog shows its next walk animation frame, may change its offset or its direction,
    ///     leaves a ghost, and takes a step.
    /// </summary>
    /// <param name="gameTime">Not used. The prog counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        _playfieldBounds = playField.PlayfieldWall.PlayfieldBounds;
        if (!this.IsAlive())
            return;

        if (!_hasPickedFirstDirection)
        {
            _hasPickedFirstDirection = true;
            TurnToNewDirection(playField);
        }

        if (playField.RobotsFrozen())
            return;

        if (_beatArcadeFrameTimer.Tick(BeatIntervalArcadeFrames))
            ActOnBeat(playField);
    }

    /// <summary>Draws the ghosts, oldest first, and then the prog. Each is drawn as a one-colour shape on a one-colour box.</summary>
    /// <param name="spriteBatch">What the prog is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        var frames = _getAnimationFrames();
        var animationFrame = frames[GetWalkAnimationFrameIndex()];

        // The oldest ghost is drawn first, so that newer ghosts cover older ones. Each ghost keeps the animation frame the prog had when it left the ghost behind.
        for (var i = _ghosts.Count - 1; i >= 0; i--)
        {
            var ghost = _ghosts[i];
            _textureSet.BlitterDraw.DrawSpriteSolidWithBackground(
                spriteBatch,
                frames[ghost.AnimationFrameIndex],
                GetBoundsAt(ghost.Position),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ProgTuning.GhostBackgroundPaletteIndex),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ProgTuning.GhostShapePaletteIndex));
        }

        _textureSet.BlitterDraw.DrawSpriteSolidWithBackground(
            spriteBatch,
            animationFrame,
            GetBounds(),
            _textureSet.BlitterDraw.GetPaletteIndexColour(ProgTuning.BackgroundPaletteIndex),
            _textureSet.BlitterDraw.GetPaletteIndexColour(ProgTuning.ShapePaletteIndex));
    }

    /// <summary>
    ///     The box the prog takes up on the screen. It is the size of the family member the prog used to be.
    /// </summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, _collisionSize.Width, _collisionSize.Height);
    }

    /// <summary>The walk animation frame the prog is showing.</summary>
    /// <returns>The animation frame that is showing.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>PROG</c>, which sets the picture pointer <c>OPICT</c> from the family
    ///             member's walk pictures.
    ///         </item>
    ///         <item>
    ///             Disassembly: the prog's animation frame pointer at <c>$0002,X</c>, which stays on the family member's walk
    ///             animation frame until the prog is killed.
    ///         </item>
    ///     </list>
    /// </remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _getAnimationFrames()[GetWalkAnimationFrameIndex()];
    }

    /// <summary>
    ///     The sprite that is blown apart when the prog is killed. It is a special sprite for this, not one of the family
    ///     member's animation frames.
    /// </summary>
    /// <returns>The sprite that is blown apart.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PRGKIL</c> swaps the sprite to the 12x16 <c>PGXPIC</c>.</item>
    ///         <item>Disassembly: <c>PROG_COLLISION_DETECTION</c>, <c>$1F40</c>, <c>LDD #$1F68 / STD $0002,X</c>.</item>
    ///     </list>
    /// </remarks>
    public Texture2D GetExplosionAnimationFrameTexture()
    {
        return _textureSet.ProgBurstTexture;
    }

    /// <summary>
    ///     The box the explosion starts in. It is at the prog's top-left corner, and it is the size of the sprite that is
    ///     blown apart.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>PRGKIL</c>, which calls <c>EXST</c> (a jump to <c>EXSTV</c> in
    ///             <c>RRX7.ASM</c>) and swaps the sprite without moving the object.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    ///     The arcade moves the corner left or up when the prog is close to the right wall or the bottom wall, so that
    ///     the explosion starts no further right than <see cref="ExplosionColumnsFromRightWallMin" /> columns from the right
    ///     wall and no lower than <see cref="ExplosionRowsFromBottomWallMin" /> rows from the bottom wall (<c>$1F45</c> to
    ///     <c>$1F53</c>).
    /// </remarks>
    public Rectangle GetExplosionBounds()
    {
        var x = _position.X;
        var y = _position.Y;
        if (_playfieldBounds is { } playfieldBounds)
        {
            var rightLimit = playfieldBounds.Right - ScreenSize.ToPortPixelsFromColumns(ExplosionColumnsFromRightWallMin);
            var bottomLimit = playfieldBounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(ExplosionRowsFromBottomWallMin);
            x = Math.Min(x, rightLimit);
            y = Math.Min(y, bottomLimit);
        }

        return new Rectangle(
            x,
            y,
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.ProgBurstSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.ProgBurstSize.Height));
    }

    /// <summary>Kills the prog at once. All that is seen is the strip explosion.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>PRGKIL</c>. The object is gone at once, and only the strip
    ///             explosion is left.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Prog));
    }

    /// <inheritdoc />
    /// <remarks>A prog's walk goes left, right, up or down, so a slanting way shows the walk to the side.</remarks>
    public void Face(Direction8 way)
    {
        _direction = way.ToIntVector().X switch
        {
            < 0 => Direction8.Left,
            > 0 => Direction8.Right,
            _ => way
        };
        _walkCycleIndex = 0;
        ShowWalkAnimationFrame();
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        Face(way);
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>Each step of its walk shows the next frame and leaves a ghost, as a step does in the game.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
        if (!_runOff.IsNextFrameDue())
            return;

        _walkCycleIndex = (_walkCycleIndex + 1) % WalkCycle.Length;
        ShowWalkAnimationFrame();
        _ghosts.Insert(0, new ProgGhost(_position, GetWalkAnimationFrameIndex()));
        if (_ghosts.Count > ProgTuning.GhostCount)
            _ghosts.RemoveAt(_ghosts.Count - 1);
    }

    /// <summary>
    ///     Works out which animation frame a walk shows at a step of its cycle, as a place in the prog's family member's
    ///     animation frames.
    /// </summary>
    /// <param name="walkSequence">The walk.</param>
    /// <param name="walkCycleIndex">The step of the walk's cycle, from 0 to <see cref="WalkCycleLength" /> less 1.</param>
    /// <returns>The place of the animation frame, counting from 0.</returns>
    internal static int GetWalkAnimationFrameIndex(WalkSequence walkSequence, int walkCycleIndex)
    {
        return ((int)walkSequence * 3) + WalkCycle[walkCycleIndex];
    }

    /// <summary>Works out which walk a prog shows for the way it is going.</summary>
    /// <param name="direction">The way the prog is going.</param>
    /// <returns>The walk to show. A prog only goes left, right, up or down, so any other way shows the up walk.</returns>
    internal static WalkSequence GetWalkSequence(Direction8 direction)
    {
        return direction switch
        {
            Direction8.Left => WalkSequence.Left,
            Direction8.Right => WalkSequence.Right,
            Direction8.Down => WalkSequence.Down,
            _ => WalkSequence.Up
        };
    }

    /// <summary>The animation frame each ghost shows, newest first.</summary>
    internal IReadOnlyList<int> GetGhostFrames()
    {
        var frames = new List<int>(_ghosts.Count);
        foreach (var ghost in _ghosts)
            frames.Add(ghost.AnimationFrameIndex);

        return frames;
    }

    /// <summary>Where each ghost is, newest first.</summary>
    internal IReadOnlyList<IntVector2> GetGhostTrail()
    {
        var positions = new List<IntVector2>(_ghosts.Count);
        foreach (var ghost in _ghosts)
            positions.Add(ghost.Position);

        return positions;
    }

    /// <summary>
    ///     Which walk animation frame the prog is showing. It comes from the set for the way the prog is walking, in the
    ///     order <see cref="WalkCycle" /> gives.
    /// </summary>
    internal int GetWalkAnimationFrameIndex()
    {
        return _animationFrameIndex;
    }

    /// <summary>
    ///     What the prog does on its <see cref="ArcadeFrameTimer">beat</see>. It shows its next walk animation frame, takes a step, may change its offset
    ///     or its direction, and leaves a ghost where it was.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PROG</c> to <c>PROG3</c>.</item>
    ///         <item>
    ///             Disassembly: <c>ANIMATE_PROG</c> (<c>$1EAB</c>). When a step would leave the playfield, it is not taken and the
    ///             prog picks a new direction, but not a new offset.
    ///         </item>
    ///     </list>
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        AdvanceWalkAnimation();

        var positionBeforeStep = _position;
        if (TryTakeStep(playField))
            ChangeCourseByChance(playField);
        else
            TurnToNewDirection(playField);

        LeaveGhost(positionBeforeStep);
    }

    /// <summary>Shows the next frame of the walk animation. It moves on at every beat, even when the prog cannot take its step.</summary>
    private void AdvanceWalkAnimation()
    {
        _walkCycleIndex = (_walkCycleIndex + 1) % WalkCycle.Length;
        ShowWalkAnimationFrame();
    }

    /// <summary>Takes a step the way the prog is walking, unless it would leave the playfield.</summary>
    /// <param name="playField">The playfield, whose wall the prog must not go into.</param>
    /// <returns>True when the step was taken.</returns>
    private bool TryTakeStep(PlayField playField)
    {
        var next = _position + GetStep();
        var nextBounds = GetBoundsAt(next);
        if (!WallLimits.IsClearOfWall(playField.PlayfieldWall.PlayfieldBounds, nextBounds))
            return false;

        _position = next;
        return true;
    }

    /// <summary>
    ///     Now and then changes how far off the player the spot is that the prog heads for, and now and then its direction. The
    ///     offset comes first, because the direction depends on it.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    private void ChangeCourseByChance(PlayField playField)
    {
        if (_random.Next(ThresholdRandomRange) > ReOffsetThreshold256)
            SetRandomOffsets();
        if (_random.Next(ThresholdRandomRange) > ReDirectionThreshold256)
            TurnToNewDirection(playField);
    }

    /// <summary>Gets the step the prog takes the way it is walking: left, right, up or down, never diagonally.</summary>
    /// <remarks>Disassembly: <c>PROG_ANIMATION_TABLES</c> (<c>$1FCC</c>).</remarks>
    private IntVector2 GetStep()
    {
        var stepX = ScreenSize.ToPortPixelsFromColumns(StepXColumns);
        var stepY = ScreenSize.ToPortPixelsFromArcadePixels(StepYRows);
        return _direction switch
        {
            Direction8.Left => new IntVector2(-stepX, 0),
            Direction8.Right => new IntVector2(stepX, 0),
            Direction8.Up => new IntVector2(0, -stepY),
            _ => new IntVector2(0, stepY)
        };
    }

    /// <summary>Shows the animation frame for the way the prog is walking and how far through the walk it is.</summary>
    private void ShowWalkAnimationFrame()
    {
        _animationFrameIndex = GetWalkAnimationFrameIndex(GetWalkSequence(_direction), _walkCycleIndex);
    }

    /// <summary>Picks a new direction. The walk starts again from its first animation frame on the next <see cref="ArcadeFrameTimer">beat</see>.</summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>Disassembly: <c>CHANGE_PROG_DIRECTION</c> (<c>$1E71</c>), <c>LDA #$FD</c> at <c>$1EA5</c>.</remarks>
    private void TurnToNewDirection(PlayField playField)
    {
        _direction = GetRandomDirection(playField);
        _walkCycleIndex = WalkCycle.Length - 1;
    }

    /// <summary>The prog's box, as it would be at another place. It is used to draw the ghosts.</summary>
    /// <param name="position">Where the top-left corner of the box is.</param>
    private Rectangle GetBoundsAt(IntVector2 position)
    {
        return new Rectangle(position.X, position.Y, _collisionSize.Width, _collisionSize.Height);
    }

    /// <summary>
    ///     Picks which way the prog walks next. Half the time it picks left or right, and half the time up or down, so it
    ///     never walks diagonally.
    /// </summary>
    /// <param name="playField">The playfield, which says where the player and the walls are.</param>
    /// <returns>The way to walk: left, right, up or down.</returns>
    /// <remarks>
    ///     It picks the way that leads towards the spot it is heading for.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>GPDIR</c>. When the prog is already level with the spot it is
    ///             heading for, it goes left, or up.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private Direction8 GetRandomDirection(PlayField playField)
    {
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        // A prog that was a player goes for the other player (port only, notes §158).
        var playerPosition = playField.PlayfieldPlayers.GetNearestPlayerPosition(_position, FormerPlayer);
        return _random.Next(AxisFlipSides) == 0
            ? GetSidewaysDirection(playerPosition.X, bounds)
            : GetUpOrDownDirection(playerPosition.Y, bounds);
    }

    /// <summary>Gets whether the prog goes left or right to reach the spot it is heading for.</summary>
    /// <param name="playerX">How far across the player is.</param>
    /// <param name="bounds">The inside of the wall.</param>
    /// <returns>Right when the spot is to the right of the prog, or left.</returns>
    private Direction8 GetSidewaysDirection(int playerX, Rectangle bounds)
    {
        // The player can be half a column along, but the arcade only looks at whole columns.
        var playerColumn = ScreenSize.ToWholeColumns(playerX - bounds.X);
        var destinationX = bounds.X + ScreenSize.ToPortPixelsFromColumns(playerColumn + _offsetX);
        if (destinationX > bounds.Right + ScreenSize.ToPortPixelsFromColumns(WrapMarginXColumns))
            destinationX = bounds.Left;

        return destinationX <= _position.X ? Direction8.Left : Direction8.Right;
    }

    /// <summary>Gets whether the prog goes up or down to reach the spot it is heading for.</summary>
    /// <param name="playerY">How far down the player is.</param>
    /// <param name="bounds">The inside of the wall.</param>
    /// <returns>Down when the spot is below the prog, or up.</returns>
    private Direction8 GetUpOrDownDirection(int playerY, Rectangle bounds)
    {
        var destinationY = playerY + ScreenSize.ToPortPixelsFromArcadePixels(_offsetY);
        if (destinationY > bounds.Bottom + ScreenSize.ToPortPixelsFromArcadePixels(WrapMarginYRows))
            destinationY = bounds.Top;

        return destinationY <= _position.Y ? Direction8.Up : Direction8.Down;
    }

    /// <summary>Leaves a ghost where the prog was, even if it did not take its step. Only the newest ghosts are kept.</summary>
    /// <param name="positionBeforeStep">Where the prog was before this beat.</param>
    private void LeaveGhost(IntVector2 positionBeforeStep)
    {
        var progGhost = new ProgGhost(positionBeforeStep, _animationFrameIndex);
        _ghosts.Insert(0, progGhost);
        if (_ghosts.Count > ProgTuning.GhostCount)
            _ghosts.RemoveAt(_ghosts.Count - 1);
    }

    /// <summary>
    ///     Picks at random how far off the player the spot is that the prog heads for: some columns to the left or right, and some rows above
    ///     or below. The prog keeps heading for a spot that far off until this is called again.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>GPOFF</c>. These numbers are how far off the spot the prog heads for stays from
    ///             the player.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>ANIMATE_PROG</c> (<c>$1EAB</c>).</item>
    ///     </list>
    /// </remarks>
    private void SetRandomOffsets()
    {
        _offsetX = (OffsetXRandomMax + 1 - ArcadeRandom.PickUpTo(_random, OffsetXRandomMax) - OffsetXHalfRange) *
                   OffsetXStepColumns;
        _offsetY = ((OffsetYCentre - ArcadeRandom.PickUpTo(_random, OffsetYSteps)) * OffsetYStepRows) - OffsetYSteps;
    }
}
