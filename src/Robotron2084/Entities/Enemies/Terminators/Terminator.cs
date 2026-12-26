using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Terminators;

/// <summary>
///     The Terminator is a metal skeleton with a rifle. It stalks the nearest player, walking as a hulk does at half the speed, and it takes
///     <see cref="TerminatorTuning.HitsToDestroy" /> lasers to destroy.
/// </summary>
/// <remarks>
///     This robot is the port's own. It is not in the arcade game (notes §175).
///     <list type="bullet">
///         <item>It takes a step on each <see cref="ArcadeFrameTimer">beat</see>, as often as the wave's hulks do, and goes half as far.</item>
///         <item>Touching it kills a player. It does not harm the family.</item>
///         <item>It flashes white when a laser hits it and does not destroy it.</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Terminator" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Terminator : IExplodable, IRemovable, IRunsOff
{
    /// <summary>How many <see cref="ArcadeClock.PortTicksPerSecond">ticks</see> it flashes for when it is hit.</summary>
    private const int FlashTicks = 4;

    /// <summary>The most pairs of steps it takes before it turns.</summary>
    private const int MaxStepPairsBeforeTurn = 32;

    /// <summary>How far the longer sideways step goes, in port pixels. Sideways steps go short, long, short, long.</summary>
    private const int SidewaysLongStepPixels = 4;

    /// <summary>How far the shorter sideways step goes, in port pixels.</summary>
    private const int SidewaysShortStepPixels = 3;

    /// <summary>
    ///     It does not head exactly for the player, but for a spot up to this many columns or rows to either side of them.
    /// </summary>
    private const int TargetOffset = 16;

    /// <summary>How far every step up or down goes, in port pixels.</summary>
    private const int VerticalStepPixels = 2;

    /// <summary>How big the Terminator is, in port pixels. It is the size of its sprite.</summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TerminatorCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TerminatorCollisionSize.Height));

    private readonly ArcadeFrameTimer _animationArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();

    /// <summary>The time from one <see cref="ArcadeFrameTimer">beat</see> to the next.</summary>
    private readonly int _beatIntervalArcadeFrames;

    private readonly IGameEvents _gameEvents;
    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private Direction8 _direction = Direction8.Down;
    private int _flashTicksRemaining;
    private bool _hasPickedFirstDirection;
    private int _hitsRemaining = TerminatorTuning.HitsToDestroy;
    private bool _isMovingHorizontally;
    private bool _isNextSidewaysStepLong;
    private int _newDirectionStepsRemaining;

    /// <summary>How it runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    private int _walkCycleIndex;

    /// <summary>Makes a Terminator. It picks its first direction on its first tick.</summary>
    /// <param name="entityParams">What it shares with the rest of the game: its sprites, where it announces what happens to it, and the random numbers that turn it.</param>
    /// <param name="position">Where its top-left corner is.</param>
    /// <param name="beatIntervalArcadeFrames">How long it waits between steps. A bigger number makes a slower Terminator.</param>
    public Terminator(EntityParams entityParams, IntVector2 position, int beatIntervalArcadeFrames)
    {
        ArgumentNullException.ThrowIfNull(entityParams);

        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _random = entityParams.Random;
        _beatIntervalArcadeFrames = beatIntervalArcadeFrames;
        _newDirectionStepsRemaining = GetRandomNewDirectionSteps();
        Position = position;
    }

    /// <summary>Alive until it has taken too many hits. It is never Dying, because it has no death animation.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where its top-left corner is.</summary>
    public IntVector2 Position { get; private set; }

    /// <summary>The way it is walking, which picks its walk animation.</summary>
    public WalkSequence WalkSequence => Player.GetWalkSequence(_direction);

    /// <summary>Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. On a <see cref="ArcadeFrameTimer">beat</see> it takes a step.</summary>
    /// <param name="gameTime">Not used. It counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive() || playField.RobotsFrozen())
            return;

        if (_flashTicksRemaining > 0)
            _flashTicksRemaining--;

        if (!_hasPickedFirstDirection)
        {
            SetFirstDirection(playField);
            return;
        }

        if (_animationArcadeFrameTimer.Tick(TerminatorTuning.WalkAnimationIntervalArcadeFrames))
            ShowNextAnimationFrame();

        if (_beatArcadeFrameTimer.Tick(_beatIntervalArcadeFrames))
            TakeStep(playField);
    }

    /// <summary>Draws the walk animation frame that is showing, all in white while it flashes from a hit.</summary>
    /// <param name="spriteBatch">What it is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        if (_flashTicksRemaining > 0)
            _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
        else
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box it takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(Position.X, Position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>The walk animation frame it is showing.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.TerminatorAnimationFrameTextures[Player.GetWalkAnimationFrameIndex(WalkSequence, _walkCycleIndex)];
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

    /// <summary>Kills it at once, however many hits it could still take.</summary>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Terminator));
    }

    /// <summary>Takes one laser hit. It does not die of it here: whoever hit it decides how it dies.</summary>
    /// <returns>True when the hit destroys it.</returns>
    public bool TakeHit()
    {
        _flashTicksRemaining = FlashTicks;
        _hitsRemaining--;
        return _hitsRemaining <= 0;
    }

    /// <inheritdoc />
    public void Face(Direction8 way)
    {
        _direction = way;
        _walkCycleIndex = 0;
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        Face(way);
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        Position += _runOff.Step;
        if (_runOff.IsNextFrameDue())
            ShowNextAnimationFrame();
    }

    /// <summary>Picks at random how many steps it takes before its next turn.</summary>
    private int GetRandomNewDirectionSteps()
    {
        const int stepsPerPair = 2;
        return stepsPerPair * _random.Next(1, MaxStepPairsBeforeTurn + 1);
    }

    /// <summary>
    ///     Picks which way it walks, towards a spot a random distance from the nearest player: left or right when it is
    ///     walking sideways, and up or down when it is not.
    /// </summary>
    /// <param name="playField">The playfield, which knows where the players are.</param>
    private void PickDirection(PlayField playField)
    {
        var playerPosition = playField.PlayfieldPlayers.GetNearestPlayerPosition(Position);
        var offset = _random.Next(-TargetOffset, TargetOffset);
        if (_isMovingHorizontally)
        {
            var destinationX = playerPosition.X + ScreenSize.ToPortPixelsFromColumns(offset);
            _direction = destinationX <= Position.X ? Direction8.Left : Direction8.Right;
            return;
        }

        var destinationY = playerPosition.Y + ScreenSize.ToPortPixelsFromArcadePixels(offset);
        _direction = destinationY <= Position.Y ? Direction8.Up : Direction8.Down;
    }

    /// <summary>Picks its first direction, which is always left or right.</summary>
    /// <param name="playField">The playfield.</param>
    private void SetFirstDirection(PlayField playField)
    {
        _hasPickedFirstDirection = true;
        _isMovingHorizontally = true;
        PickDirection(playField);
    }

    /// <summary>Moves the walk animation on to its next frame, and from the last back to the first.</summary>
    private void ShowNextAnimationFrame()
    {
        _walkCycleIndex = (_walkCycleIndex + 1) % Player.WalkCycleLength;
    }

    /// <summary>Takes one step. It turns after its last step in a line, or instead of a step that would go into the wall.</summary>
    /// <param name="playField">The playfield.</param>
    private void TakeStep(PlayField playField)
    {
        var stepPixels = VerticalStepPixels;
        if (_isMovingHorizontally)
            stepPixels = _isNextSidewaysStepLong ? SidewaysLongStepPixels : SidewaysShortStepPixels;

        _isNextSidewaysStepLong = !_isNextSidewaysStepLong;
        var next = Position + (_direction.ToIntVector() * stepPixels);
        var isStepClear = WallLimits.IsClearOfWall(playField.GetPlayfieldBounds(), new Rectangle(next.X, next.Y, CollisionSize.Width, CollisionSize.Height));
        if (isStepClear)
            Position = next;

        if (!isStepClear || --_newDirectionStepsRemaining <= 0)
            Turn(playField);
    }

    /// <summary>Turns it: from walking sideways to walking up or down, or the other way about.</summary>
    /// <param name="playField">The playfield.</param>
    private void Turn(PlayField playField)
    {
        _newDirectionStepsRemaining = GetRandomNewDirectionSteps();
        _isMovingHorizontally = !_isMovingHorizontally;
        _isNextSidewaysStepLong = false;
        PickDirection(playField);
    }
}
