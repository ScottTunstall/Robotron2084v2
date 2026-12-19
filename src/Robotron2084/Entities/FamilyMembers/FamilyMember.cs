using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Entities.SkullMarkers;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.FamilyMembers;

/// <summary>
///     A family member the player is trying to rescue: Mikey, Mommy or Daddy. It wanders about until it is rescued,
///     killed or caught by a brain.
/// </summary>
/// <seealso cref="Brain" />
/// <seealso cref="SkullMarker" />
/// <remarks>
///     It acts on a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     <see cref="_firstStepTicksRemaining" /> counts the <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> before its first <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     <list type="bullet">
///         <item>Original source: <c>RRH11.ASM</c>, routine <c>HUMAN</c> (with the <c>HUMATB</c> walk table)</item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$02B2</c> (<c>INITIALISE_FAMILY_MEMBERS</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.FamilyMemberRescued" />, <see cref="GameEventKind.FamilyMemberKilled" /> and <see cref="GameEventKind.FamilyMemberReprogrammingBegan" /> to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class FamilyMember : IEntity, IAnimationFrameSource, IRemovable, IBrainVictim, IRunsOff
{
    /// <summary>
    ///     How long a family member waits between steps. This number is different from the arcade's on purpose. Do not
    ///     change it back.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HUMAN</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>).</item>
    ///     </list>
    /// </remarks>
    internal const int BeatIntervalArcadeFrames = 16;

    /// <summary>How many steps each direction block of the walk table has.</summary>
    internal const int SubStepsPerDirection = 4;

    /// <summary>How many animation frames are in each of a family member's walk sets.</summary>
    private const int AnimationFramesPerSet = 3;

    /// <summary>
    ///     The most <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> a family member waits before
    ///     its first step, so that a group of family members does not all start together.
    /// </summary>
    private const int FirstStepMaxTicks = 8;

    /// <summary>The most steps a family member takes before it picks a new direction.</summary>
    private const int NewDirectionMaxSteps = 128;

    /// <summary>How many direction blocks the walk table has, one for each way a family member can walk.</summary>
    private const int PossibleDirections = 8;

    /// <summary>
    ///     Which set of three animation frames each direction block uses. Walking diagonally uses the left set or the
    ///     right set.
    /// </summary>
    private static readonly int[] AnimationFrameGroupByDirection = [0, 1, 2, 3, 0, 1, 1, 0];

    /// <summary>
    ///     The walk table: for each way a family member can walk, the steps of its walk. Each step says how far to go
    ///     sideways and how far up or down, in arcade pixels, and which animation frame to show.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRH11.ASM</c> <c>HUMATB</c>. Each step is an animation frame number, with how far
    ///             to go sideways and how far up or down.
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>).</item>
    ///     </list>
    /// </remarks>
    private static readonly (int Dx, int Dy, int Frame)[] Steps =
    {
        // Walking left.
        (-2, 0, 0), (-1, 0, 1), (-2, 0, 0), (-1, 0, 2),
        // Walking right.
        (2, 0, 0), (1, 0, 1), (2, 0, 0), (1, 0, 2),
        // Walking down.
        (0, 1, 0), (0, 1, 1), (0, 1, 0), (0, 1, 2),
        // Walking up.
        (0, -1, 0), (0, -1, 1), (0, -1, 0), (0, -1, 2),
        // Walking up and to the left.
        (-2, -1, 0), (-1, -1, 2), (-2, -1, 0), (-1, -1, 2),
        // Walking up and to the right.
        (2, -1, 0), (1, -1, 1), (2, -1, 0), (1, -1, 2),
        // Walking down and to the right.
        (2, 1, 0), (1, 1, 1), (2, 1, 0), (1, 1, 2),
        // Walking down and to the left.
        (-2, 1, 0), (-1, 1, 1), (-2, 1, 0), (-1, 1, 1)
    };

    /// <summary>Times the family member's <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see>.</summary>
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();

    private readonly IContactTestStrategy _contactTestStrategy;
    private readonly IGameEvents _gameEvents;
    private readonly Random _random;
    private readonly TextureSet _textureSet;

    /// <summary>Which walk animation frame is showing, counted through this family member's own animation frames.</summary>
    private int _animationFrameIndex;

    /// <summary>Which direction block of the walk table (see <see cref="Steps" />) the family member is using.</summary>
    private int _directionBlock;

    /// <summary>
    ///     <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">Ticks</see> left before the family member takes its first step. Each family member gets its own number, so a group
    ///     does not all step together.
    /// </summary>
    private int _firstStepTicksRemaining;

    /// <summary>Steps left before the family member picks a new direction.</summary>
    private int _newDirectionStepsRemaining;

    private IntVector2 _position;

    /// <summary>How the family member runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>Which step of the direction block comes next.</summary>
    private int _subStep;

    /// <summary>
    ///     Makes one family member. It picks at random which way it walks first, and how long it waits before its first
    ///     step.
    /// </summary>
    /// <param name="entityParams">
    ///     What the family member shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick its direction, how many steps it takes before it turns, and its wait before the first step.
    /// </param>
    /// <param name="position">Where the family member's top-left corner is.</param>
    /// <param name="kind">Which family member it is. This decides its animation frames and its size.</param>
    public FamilyMember(
        EntityParams entityParams,
        IntVector2 position,
        FamilyMemberKind kind)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _contactTestStrategy = entityParams.ContactTestStrategy;
        _position = position;
        Kind = kind;
        _random = entityParams.Random;
        _directionBlock = entityParams.Random.Next(PossibleDirections);
        _newDirectionStepsRemaining = 1 + entityParams.Random.Next(NewDirectionMaxSteps);
        _firstStepTicksRemaining = 1 + entityParams.Random.Next(FirstStepMaxTicks);
    }

    /// <summary>
    ///     True while a brain is reprogramming this family member. Until that is over, it cannot walk, be rescued or be
    ///     killed.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRB10.ASM</c> <c>BMUT</c>. The family member is taken off the family list while the
    ///             brain has hold of it.
    ///         </item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>).</item>
    ///     </list>
    /// </remarks>
    public bool IsBeingReprogrammed { get; private set; }

    /// <summary>Which family member this is: Mikey, Mommy or Daddy. This decides its animation frames and its size.</summary>
    public FamilyMemberKind Kind { get; }

    /// <summary>Alive until it is killed, rescued or reprogrammed.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the family member's top-left corner is.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HUMAN</c>, the OBJX/OBJY registers.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>).</item>
    ///     </list>
    /// </remarks>
    public IntVector2 Position => _position;

    /// <summary>Which animation frame is showing, as a place in the family member's own walk frames (test hook).</summary>
    internal int AnimationFrameIndex => _animationFrameIndex;

    /// <summary>This family member's place in the family list.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HUMAN</c> (ROM <c>$B354</c>).</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>).</item>
    ///     </list>
    ///     A brain chases a place in the list, not a person. That is why every brain on a wave can chase the same
    ///     family member (notes §18.8).
    /// </remarks>
    internal int FamilySlot { get; set; }

    /// <summary>How many steps the family member has taken.</summary>
    internal int StepCount { get; private set; }

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. On a
    ///     <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> the family member takes the next step of its walk.
    /// </summary>
    /// <param name="gameTime">Not used. The family member counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     If the step is blocked, it picks a new direction.
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        // Unlike the robots, family members do not wait for the wave to start. They walk about while the robots are still appearing.
        if (!this.IsAlive() || IsBeingReprogrammed)
            return;

        if (_firstStepTicksRemaining > 0)
        {
            // When this wait is over, the family member has its first beat on this tick.
            if (--_firstStepTicksRemaining > 0)
                return;
        }
        else if (!_beatArcadeFrameTimer.Tick(BeatIntervalArcadeFrames))
        {
            return;
        }

        ActOnBeat(playField);
    }

    /// <summary>
    ///     Draws the walk animation frame. While the family member is being reprogrammed, it is drawn as a flashing
    ///     two-colour shape.
    /// </summary>
    /// <param name="spriteBatch">What the family member is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        var frames = Kind.GetAnimationFrames(_textureSet);

        if (IsBeingReprogrammed)
        {
            // A family member being reprogrammed is drawn as a one-colour shape on a one-colour box. Both colours keep changing.
            _textureSet.BlitterDraw.DrawSpriteSolidWithBackground(
                spriteBatch,
                frames[_animationFrameIndex],
                GetBounds(),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ReprogramTuning.BackgroundPaletteIndex),
                _textureSet.BlitterDraw.GetPaletteIndexColour(ReprogramTuning.ShapePaletteIndex));
            return;
        }

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, frames[_animationFrameIndex], GetBounds(), Color.White);
    }

    /// <summary>The box the family member takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        var (w, h) = Kind.GetArcadeCollisionSize();
        return new Rectangle(_position.X, _position.Y, ScreenSize.ToPortPixelsFromArcadePixels(w),
            ScreenSize.ToPortPixelsFromArcadePixels(h));
    }

    /// <summary>The walk animation frame the family member is showing.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return Kind.GetAnimationFrames(_textureSet)[_animationFrameIndex];
    }

    /// <summary>Kills the family member. It is gone at once, with no death animation.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>DMAOFF</c>.</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> <c>INITIALISE_FAMILY_MEMBERS</c> (<c>$02B2</c>).</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.FamilyMemberKilled, Position));
    }

    /// <summary>Rescues the family member.</summary>
    public void Rescue()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.FamilyMemberRescued, Position));
    }

    /// <inheritdoc />
    public void Face(Direction8 way)
    {
        _directionBlock = GetDirectionBlock(way);
        _subStep = 0;
        _animationFrameIndex = GetWalkAnimationFrameIndex(_directionBlock, _subStep);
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

        _subStep = (_subStep + 1) % SubStepsPerDirection;
        _animationFrameIndex = GetWalkAnimationFrameIndex(_directionBlock, _subStep);
    }

    /// <summary>Works out which block of the walk table is the walk in a direction.</summary>
    /// <param name="direction">The way the family member walks.</param>
    /// <returns>The block, from 0 to 7, in the walk table's order: left, right, down, up, then the four diagonals.</returns>
    internal static int GetDirectionBlock(Direction8 direction)
    {
        return direction switch
        {
            Direction8.Left => 0,
            Direction8.Right => 1,
            Direction8.Down => 2,
            Direction8.Up => 3,
            Direction8.UpLeft => 4,
            Direction8.UpRight => 5,
            Direction8.DownRight => 6,
            _ => 7
        };
    }

    /// <summary>Gets how far a step of a family member's walk goes sideways.</summary>
    /// <param name="directionBlock">The walk table's block for the way it is walking (<see cref="GetDirectionBlock" />).</param>
    /// <param name="subStep">The step of the block, from 0 to <see cref="SubStepsPerDirection" /> less 1.</param>
    /// <returns>How far it goes, in arcade pixels: less than 0 to the left, more than 0 to the right.</returns>
    internal static int GetSidewaysStepArcadePixels(int directionBlock, int subStep)
    {
        return Steps[(directionBlock * SubStepsPerDirection) + subStep].Dx;
    }

    /// <summary>
    ///     The longer side of the family member's box, in port pixels. When a family member is put on the field, a square
    ///     this big is kept clear for it.
    /// </summary>
    /// <param name="kind">Which family member.</param>
    /// <returns>The length of the square's side, in port pixels.</returns>
    internal static int GetSpawnSquarePortPixels(FamilyMemberKind kind)
    {
        var (width, height) = kind.GetArcadeCollisionSize();
        return ScreenSize.ToPortPixelsFromArcadePixels(Math.Max(width, height));
    }

    /// <summary>
    ///     Works out which animation frame a family member shows on a step of its walk, as a place in its own animation
    ///     frames.
    /// </summary>
    /// <param name="directionBlock">The walk table's block for the way it is walking (<see cref="GetDirectionBlock" />).</param>
    /// <param name="subStep">The step of the block, from 0 to <see cref="SubStepsPerDirection" /> less 1.</param>
    /// <returns>The place of the animation frame, counting from 0.</returns>
    internal static int GetWalkAnimationFrameIndex(int directionBlock, int subStep)
    {
        var frame = Steps[(directionBlock * SubStepsPerDirection) + subStep].Frame;
        return (AnimationFramesPerSet * AnimationFrameGroupByDirection[directionBlock]) + frame;
    }

    /// <summary>
    ///     Finds the player who rescues this family member by touching them. That player scores a bonus that grows with
    ///     each rescue, and the bonus is shown where the family member stood.
    /// </summary>
    /// <param name="players">The players.</param>
    /// <returns>The rescue, or null when no living player touches this family member or it cannot be grasped.</returns>
    /// <remarks>
    ///     <para>
    ///         Original source: <c>RRG23.ASM</c> <c>COLCHK</c>, and <c>RRH11.ASM</c> <c>HUMKIL</c> for the score shown. The
    ///         touch leaves <c>PCFLG</c> set, so it is a bonus and no skull, and the player is not harmed.
    ///     </para>
    ///     <para>
    ///         Port only: when both players touch the same family member, the player nearer to them is credited. If both are
    ///         the same distance away, one of the two is picked at random.
    ///     </para>
    ///     <para>
    ///         TODO: a player who is close to a family member that the other player rescued should be marked "DENIED" (denied
    ///         the points). Not built yet; tracked in notes §159.
    ///     </para>
    /// </remarks>
    internal PlayerRescuedFamilyMemberResult? GetRescue(PlayerList players)
    {
        if (!IsGraspable())
            return null;

        // Nothing is made unless a player touches: this is asked of every family member on every tick, and nearly every
        // time the answer is nobody.
        var touchingPlayers = players.GetAliveTouching(this, _contactTestStrategy);
        if (touchingPlayers.Count == 0)
            return null;

        PlayerList touchingPlayerList = [.. touchingPlayers];
        return new PlayerRescuedFamilyMemberResult(this, PickRescuer(touchingPlayerList.GetNearestPlayers(Position)));
    }

    /// <summary>Starts the reprogramming. The family member stops walking and starts flashing.</summary>
    internal void BeginReprogramming()
    {
        IsBeingReprogrammed = true;
        _gameEvents.Raise(new GameEvent(GameEventKind.FamilyMemberReprogrammingBegan, Position));
    }

    /// <summary>Finishes the reprogramming. The family member is gone.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>PROGST</c>.</item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>).</item>
    ///     </list>
    /// </remarks>
    internal void FinishReprogramming()
    {
        IsBeingReprogrammed = false;
        LifeState = EntityLifeState.Dead;
    }

    /// <summary>Says whether this family member is on the field and free: alive, and not being held by a brain.</summary>
    /// <remarks>
    ///     A family member that is dead or being reprogrammed is off the family list, so nothing can chase, catch, kill or
    ///     rescue it.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HTAB</c></item>
    ///         <item>
    ///             Disassembly: <c>asm/robomame.asm</c> at <c>REMOVE_FAMILY_LIST_ENTRY</c> (<c>$021C</c>), which
    ///             <c>FAMILY_MEMBER_SAVED_KILLED_OR_PROGGED</c> (<c>$033D</c>) calls first
    ///         </item>
    ///     </list>
    /// </remarks>
    internal bool IsGraspable()
    {
        return this.IsAlive() && !IsBeingReprogrammed;
    }

    /// <summary>Puts the family member somewhere without walking it there.</summary>
    /// <param name="position">Where to put the family member.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BMUT</c>, which lifts the family member up and drops it.</item>
    ///         <item>Disassembly: <c>BEGIN_PROGRAMMING_FAMILY_MEMBER</c> (<c>$1CC2</c>).</item>
    ///     </list>
    /// </remarks>
    internal void MoveTo(IntVector2 position)
    {
        _position = position;
    }

    /// <summary>True when the family member's next step would touch an electrode that is still standing.</summary>
    /// <param name="next">The box the family member would take up after the step.</param>
    /// <param name="playField">The playfield, which holds the electrodes.</param>
    private static bool IsOverlappingLivingElectrode(Rectangle next, PlayField playField)
    {
        return playField.PlayfieldEntities.Electrodes.HasAliveTouching(next);
    }

    /// <summary>Picks one of the nearest players, by chance when more than one is as near as the others.</summary>
    /// <param name="nearestPlayers">The players nearest this family member. There is at least one.</param>
    private Player PickRescuer(PlayerList nearestPlayers)
    {
        return nearestPlayers.Count == 1 ? nearestPlayers[0] : nearestPlayers[_random.Next(nearestPlayers.Count)];
    }

    /// <summary>
    ///     What the family member does on its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. It takes the next
    ///     step of its walk.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     If the step is blocked, it picks a new direction.
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        StepCount++;

        var (dx, dy, _) = Steps[(_directionBlock * SubStepsPerDirection) + _subStep];
        _animationFrameIndex = GetWalkAnimationFrameIndex(_directionBlock, _subStep);

        // The walk table is in arcade pixels, so the step is changed to port pixels.
        var possibleNextPosition = _position + (new IntVector2(dx, dy) * ScreenSize.ToPortPixelsFromArcadePixels(1));
        var nextPosition = GetBounds() with { X = possibleNextPosition.X, Y = possibleNextPosition.Y };
        if (playField.HitsWall(nextPosition) || IsOverlappingLivingElectrode(nextPosition, playField))
        {
            // The step would go into the wall or a live electrode, so the family member stays where it is and picks a new direction.
            PickNewDirection();
            return;
        }

        _position = possibleNextPosition;
        _subStep = (_subStep + 1) % SubStepsPerDirection;
        if (--_newDirectionStepsRemaining <= 0)
            PickNewDirection();
    }

    /// <summary>Picks a new direction at random, and picks at random how many steps to take before the next change.</summary>
    private void PickNewDirection()
    {
        _directionBlock = _random.Next(PossibleDirections);
        _subStep = 0;
        _animationFrameIndex = AnimationFramesPerSet * AnimationFrameGroupByDirection[_directionBlock];
        _newDirectionStepsRemaining = 1 + _random.Next(NewDirectionMaxSteps);
    }

    /// <inheritdoc />
    void IBrainVictim.BeginReprogramming()
    {
        BeginReprogramming();
    }

    /// <inheritdoc />
    /// <remarks>The prog keeps the family member's look.</remarks>
    Prog IBrainVictim.CreateProg(EntityParams entityParams)
    {
        return new Prog(entityParams, Position, Kind);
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
}
