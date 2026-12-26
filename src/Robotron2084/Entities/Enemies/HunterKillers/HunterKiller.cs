using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.HunterKillers;

/// <summary>
///     The hunter killer is a huge flying gunship. It comes down through the top wall, then flies as an enforcer does and
///     fires white lasers at the nearest player. It takes <see cref="HunterKillerTuning.HitsToDestroy" /> lasers to destroy.
/// </summary>
/// <remarks>
///     This robot is the port's own. It is not in the arcade game (notes §175).
///     <list type="bullet">
///         <item>It has a sprite for up, down, left and right, and shows the one nearest the way it is flying.</item>
///         <item>Touching it kills a player, but its flames are only for show (<see cref="HunterKillerFlames" />). It does not harm the family.</item>
///         <item>It cannot fire until it is inside the wall.</item>
///         <item>It flashes white when a laser hits it and does not destroy it.</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.HunterKiller" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class HunterKiller : IExplodable, IRemovable, IRunsOff
{
    /// <summary>
    ///     How fast it goes for each pixel of the gap to the spot it is heading for, in 256ths of a pixel a move. So it covers
    ///     a 128th of the gap on each move, and slows down as it gets near.
    /// </summary>
    private const int ApproachSubpixelsPerPixel = 2;

    /// <summary>How many fiftieths of a second pass between one <see cref="ArcadeFrameTimer">beat</see> and the next. It is the enforcer's.</summary>
    private const int BeatIntervalArcadeFrames = 3;

    /// <summary>It heads for a random spot up to this many columns or rows to either side of being right over the player.</summary>
    private const int DestinationOffset = 16;

    /// <summary>How many <see cref="ArcadeClock.PortTicksPerSecond">ticks</see> it flashes for when it is hit.</summary>
    private const int FlashTicks = 4;

    /// <summary>The most <see cref="ArcadeFrameTimer">beats</see> it heads for one spot before it picks another.</summary>
    private const int MaxBeatsToDestination = 32;

    /// <summary>How big it is, in port pixels. It is the size of its sprite, without the flames.</summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HunterKillerCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.HunterKillerCollisionSize.Height));

    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private readonly HunterKillerFlames _flames;
    private readonly IGameEvents _gameEvents;

    /// <summary>Times its moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private int _flashTicksRemaining;
    private int _hitsRemaining = HunterKillerTuning.HitsToDestroy;
    private int _newDestinationBeatsRemaining;

    /// <summary>The fraction of a pixel left over from its last move, in 256ths of a pixel.</summary>
    private IntVector2 _remainderSubpixels;

    /// <summary>How it runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    private int _ticksToFire;

    /// <summary>How far it goes on each move, sideways and up or down, in 256ths of a pixel.</summary>
    private IntVector2 _velocitySubpixels;

    /// <summary>Makes a hunter killer above the top wall, about to come down through its door.</summary>
    /// <param name="entityParams">
    ///     What it shares with the rest of the game: its sprites, where it announces what happens to it, and the random numbers
    ///     that pick where it flies and when it fires.
    /// </param>
    /// <param name="doorCentre">The middle of the open door in the top wall, in port pixels.</param>
    public HunterKiller(EntityParams entityParams, IntVector2 doorCentre)
    {
        ArgumentNullException.ThrowIfNull(entityParams);

        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _random = entityParams.Random;
        _flames = new HunterKillerFlames(entityParams.TextureSet);
        _ticksToFire = GetRandomTicksToFire();
        Position = new IntVector2(doorCentre.X - (CollisionSize.Width / 2), doorCentre.Y - CollisionSize.Height);
    }

    /// <summary>True until all of it is inside the wall.</summary>
    public bool IsComingIn { get; private set; } = true;

    /// <summary>Alive until it has taken too many hits. It is never Dying, because it has no death animation.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where its top-left corner is.</summary>
    public IntVector2 Position { get; private set; }

    /// <summary>The way it is facing.</summary>
    public WalkSequence WalkSequence { get; private set; } = WalkSequence.Down;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>. It moves, and once it is inside the wall it picks
    ///     where to head for on a <see cref="ArcadeFrameTimer">beat</see>, and fires when it is time to.
    /// </summary>
    /// <param name="gameTime">Not used. It counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        _flames.Tick();
        if (playField.RobotsFrozen())
            return;

        if (_flashTicksRemaining > 0)
            _flashTicksRemaining--;

        if (_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce(playField);

        if (IsComingIn)
            return;

        if (_beatArcadeFrameTimer.Tick(BeatIntervalArcadeFrames) && --_newDestinationBeatsRemaining <= 0)
            PickDestination(playField);

        FireIfDue(playField);
    }

    /// <summary>Draws the flames and then the hunter killer over them, all in white while it flashes from a hit.</summary>
    /// <param name="spriteBatch">What it is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _flames.Draw(spriteBatch, Position, WalkSequence);
        if (_flashTicksRemaining > 0)
            _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
        else
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box it takes up on the screen, without the flames.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(Position.X, Position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>The sprite for the way it is facing.</summary>
    /// <remarks>The flames are not in it, so they never kill a player.</remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return GetTexture(_textureSet, WalkSequence);
    }

    /// <inheritdoc />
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
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.HunterKiller));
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
        WalkSequence = Player.GetWalkSequence(way);
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        Face(way);
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It has no walk, so it only moves, and its flames flicker.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _flames.Tick();
        Position += _runOff.Step;
    }

    /// <summary>Gets the sprite for a way of facing.</summary>
    /// <param name="textureSet">The textures the sprite comes from.</param>
    /// <param name="walkSequence">The way it is facing.</param>
    internal static Texture2D GetTexture(TextureSet textureSet, WalkSequence walkSequence)
    {
        return walkSequence switch
        {
            WalkSequence.Left => textureSet.HunterKillerLeftTexture,
            WalkSequence.Right => textureSet.HunterKillerRightTexture,
            WalkSequence.Up => textureSet.HunterKillerUpTexture,
            _ => textureSet.HunterKillerDownTexture
        };
    }

    /// <summary>
    ///     Works out which way it faces from how it is flying: sideways if it is going at least as fast sideways as up or
    ///     down. One that is not moving keeps facing the way it was.
    /// </summary>
    /// <param name="velocity">How far it goes on each move, sideways and up or down.</param>
    /// <param name="current">The way it is facing now.</param>
    internal static WalkSequence GetWalkSequenceForFlight(IntVector2 velocity, WalkSequence current)
    {
        if (velocity == IntVector2.Zero)
            return current;

        var isMostlySideways = Math.Abs(velocity.X) >= Math.Abs(velocity.Y);
        if (isMostlySideways)
            return velocity.X < 0 ? WalkSequence.Left : WalkSequence.Right;

        return velocity.Y < 0 ? WalkSequence.Up : WalkSequence.Down;
    }

    /// <summary>
    ///     Picks a random spot near the nearest player for it to head for, and how long until it picks again. The further away
    ///     the spot is, the faster it goes. The spot is always inside the wall.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    private void PickDestination(PlayField playField)
    {
        _newDestinationBeatsRemaining = _random.Next(1, MaxBeatsToDestination + 1);

        var playerCentre = GetNearestPlayerCentre(playField);
        var playfieldBounds = playField.GetPlayfieldBounds();
        var x = playerCentre.X - (CollisionSize.Width / 2) + ScreenSize.ToPortPixelsFromColumns(_random.Next(-DestinationOffset, DestinationOffset));
        var y = playerCentre.Y - (CollisionSize.Height / 2) + ScreenSize.ToPortPixelsFromArcadePixels(_random.Next(-DestinationOffset, DestinationOffset));
        var destination = new IntVector2(
            Math.Clamp(x, playfieldBounds.X, playfieldBounds.Right - CollisionSize.Width),
            Math.Clamp(y, playfieldBounds.Y, playfieldBounds.Bottom - CollisionSize.Height));

        _velocitySubpixels = (destination - Position) * ApproachSubpixelsPerPixel;
        WalkSequence = GetWalkSequenceForFlight(_velocitySubpixels, WalkSequence);
    }

    /// <summary>Gets where the middle of the nearest player is.</summary>
    /// <param name="playField">The playfield.</param>
    private IntVector2 GetNearestPlayerCentre(PlayField playField)
    {
        var middle = GetBounds().Center;
        var playerPosition = playField.PlayfieldPlayers.GetNearestPlayerPosition(new IntVector2(middle.X, middle.Y));
        return playerPosition + new IntVector2(
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Width) / 2,
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayerCollisionSize.Height) / 2);
    }

    /// <summary>Makes one move: down through the door while it is coming in, and after that wherever it is flying.</summary>
    /// <param name="playField">The playfield.</param>
    private void MoveOnce(PlayField playField)
    {
        var playfieldBounds = playField.GetPlayfieldBounds();
        if (!IsComingIn)
        {
            FlyOnce(playfieldBounds);
            return;
        }

        var y = Math.Min(playfieldBounds.Y, Position.Y + HunterKillerTuning.ComeInPixelsPerMove);
        Position = Position with { Y = y };
        IsComingIn = y < playfieldBounds.Y;
    }

    /// <summary>Flies on by one move, and stops at the wall.</summary>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    private void FlyOnce(Rectangle playfieldBounds)
    {
        var subpixels = _remainderSubpixels + _velocitySubpixels;
        var step = new IntVector2(subpixels.X >> ScreenSize.SubpixelBits, subpixels.Y >> ScreenSize.SubpixelBits);
        _remainderSubpixels = subpixels - (step * ScreenSize.SubpixelsPerPixel);
        Position = new IntVector2(
            Math.Clamp(Position.X + step.X, playfieldBounds.X, playfieldBounds.Right - CollisionSize.Width),
            Math.Clamp(Position.Y + step.Y, playfieldBounds.Y, playfieldBounds.Bottom - CollisionSize.Height));
    }

    /// <summary>Counts down to its next shot, and fires a laser from its middle at the nearest player when the count runs out.</summary>
    /// <param name="playField">The playfield.</param>
    private void FireIfDue(PlayField playField)
    {
        if (--_ticksToFire > 0)
            return;

        _ticksToFire = GetRandomTicksToFire();
        var muzzle = GetBounds().Center;
        playField.MidWaveSpawners.HunterKillerLaserSpawner.Spawn(new IntVector2(muzzle.X, muzzle.Y), GetNearestPlayerCentre(playField));
    }

    /// <summary>Picks at random how many ticks it waits before its next shot.</summary>
    private int GetRandomTicksToFire()
    {
        return _random.Next(HunterKillerTuning.MinTicksBetweenShots, HunterKillerTuning.MaxTicksBetweenShots + 1);
    }
}
