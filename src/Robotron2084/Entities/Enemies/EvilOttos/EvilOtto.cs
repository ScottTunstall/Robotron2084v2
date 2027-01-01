using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Gorfs;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.EvilOttos;

/// <summary>
///     The EvilOtto is an enemy that bounces across the playfield and hurries the players up when few robots are left. It chases one player and
///     no other, and nothing can destroy it.
/// </summary>
/// <remarks>
///     This robot is the port's own. It is not in the arcade game (notes §167).
///     <list type="bullet">
///         <item>It takes steps straight towards its player, and waits less between them the longer it has been on the playfield (<see cref="EvilOttoSpeedProgression" />).</item>
///         <item>It hops all the while, one step of a hop on each <see cref="ArcadeFrameTimer">beat</see>. The hops do not get faster.</item>
///         <item>Touching it kills any player, every electrode and every robot but a hulk (<see cref="EnemyKinds.KindsThatDieTouchingEvilOtto" />). Nobody scores for what it kills.</item>
///         <item>It bounces over the family and the enemy shots and does nothing to them.</item>
///         <item>A laser that hits it is used up, and the EvilOtto carries on as if nothing had happened.</item>
///         <item>It is drawn all in one <see cref="Colour" /> that each EvilOtto can have its own of, red like a grunt unless it is given another.</item>
///         <item>It bounces on the spot while its player is dying or waiting to come back, and leaves when that player is out of the game.</item>
///     </list>
/// </remarks>
public sealed class EvilOtto : IEntity, IAnimationFrameSource, IRunsOff
{
    /// <summary>The EvilOtto's colour when it is not given one: the red of the grunts, the arcade's colour byte <c>$07</c> (240, 0, 0).</summary>
    /// <remarks>Not from the arcade (notes §167).</remarks>
    public static readonly Color DefaultColour = RobotronColour.CreateFromByte(0x07);

    /// <summary>How big the EvilOtto is, in port pixels.</summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EvilOttoCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EvilOttoCollisionSize.Height));

    /// <summary>How high every hop goes, in port pixels.</summary>
    private static readonly int HopPixels = ScreenSize.ToPortPixelsFromArcadePixels(EvilOttoTuning.HopRows);

    private readonly ArcadeFrameTimer _animationArcadeFrameTimer = new();
    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private readonly EvilOttoSpeedProgression _evilOttoSpeedProgression = new();
    private readonly IContactTestStrategy _contactTestStrategy;
    private readonly ArcadeFrameTimer _stepArcadeFrameTimer = new();
    private readonly TextureSet _textureSet;
    private int _animationFrameIndex;

    /// <summary>Where the EvilOtto's top-left corner would be with no hop: the place on the ground it is bouncing over.</summary>
    private IntVector2 _groundPosition;

    /// <summary>How the EvilOtto runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;

    /// <summary>How many beats it has had, which says where in a hop it is.</summary>
    private int _hopBeatCount;

    /// <summary>Makes an EvilOtto.</summary>
    /// <param name="entityParams">What the EvilOtto shares with the rest of the game: its sprites and how it tells whether it touches something.</param>
    /// <param name="position">Where the EvilOtto's top-left corner is.</param>
    /// <param name="targetPlayer">The one player it chases.</param>
    /// <param name="colour">The EvilOtto's colour, or null for <see cref="DefaultColour" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityParams" /> or <paramref name="targetPlayer" /> is null.</exception>
    public EvilOtto(EntityParams entityParams, IntVector2 position, Player targetPlayer, Color? colour = null)
    {
        ArgumentNullException.ThrowIfNull(entityParams);
        ArgumentNullException.ThrowIfNull(targetPlayer);

        _textureSet = entityParams.TextureSet;
        _contactTestStrategy = entityParams.ContactTestStrategy;
        _groundPosition = position;
        Position = position;
        TargetPlayer = targetPlayer;
        Colour = colour ?? DefaultColour;
    }

    /// <summary>The EvilOtto's colour. Every pixel of its sprite is drawn in it, whatever colour the sprite's own pixels are.</summary>
    public Color Colour { get; }

    /// <summary>Alive until the player it chases is out of the game. Nothing can kill it.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the EvilOtto's top-left corner is, hop and all.</summary>
    public IntVector2 Position { get; private set; }

    /// <summary>The one player it chases.</summary>
    public Player TargetPlayer { get; }

    /// <summary>Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>: the EvilOtto hops, and takes a step towards its player when its wait between steps is over.</summary>
    /// <param name="gameTime">Not used. The EvilOtto counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive() || playField.RobotsFrozen())
            return;

        if (IsTargetPlayerOut())
        {
            LifeState = EntityLifeState.Dead;
            return;
        }

        ShowNextAnimationFrameIfDue();

        var playfieldBounds = playField.GetPlayfieldBounds();
        _evilOttoSpeedProgression.Update();
        if (_stepArcadeFrameTimer.TickInClockUnits(_evilOttoSpeedProgression.StepIntervalClockUnits))
            StepTowardsPlayer(playfieldBounds);

        if (_beatArcadeFrameTimer.Tick(EvilOttoTuning.BeatIntervalArcadeFrames))
            _hopBeatCount++;

        SetPositionInHop(playfieldBounds);
    }

    /// <summary>
    ///     Draws the animation frame that is showing in the EvilOtto's <see cref="Colour" />, through the one-colour pixel shader
    ///     (<see cref="BlitterDraw.DrawSpriteSolid" />).
    /// </summary>
    /// <param name="spriteBatch">What the EvilOtto is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Colour);
    }

    /// <summary>The box the EvilOtto takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(Position.X, Position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <inheritdoc />
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.EvilOttoAnimationFrameTextures[_animationFrameIndex];
    }

    /// <inheritdoc />
    /// <remarks>The EvilOtto looks the same whichever way it goes, so nothing changes.</remarks>
    public void Face(Direction8 way)
    {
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

    /// <summary>Finds every living enemy this EvilOtto is touching that dies of it.</summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>One result for each enemy touched, kind by kind, or none when the EvilOtto is gone.</returns>
    internal IEnumerable<EvilOttoTouchedEnemyResult> GetEnemiesTouched(PlayfieldEntities playfieldEntities)
    {
        if (!this.IsAlive())
            yield break;

        foreach (var enemyKindRow in EnemyKinds.KindsThatDieTouchingEvilOtto)
            foreach (var enemy in playfieldEntities.GetAliveTouching(enemyKindRow.Kind, this, _contactTestStrategy))
                yield return new EvilOttoTouchedEnemyResult(this, enemy, enemyKindRow);
    }

    /// <summary>
    ///     Gets how high above the ground the EvilOtto is after a number of beats. Each hop takes
    ///     <see cref="EvilOttoTuning.HopSteps" /> beats, and it is back on the ground at the end of each.
    /// </summary>
    /// <param name="hopBeats">How many beats it has had. At 0 it has not left the ground yet.</param>
    /// <returns>The height, in port pixels.</returns>
    internal static int GetHopRisePixels(int hopBeats)
    {
        var stepInHop = ((hopBeats - 1) % EvilOttoTuning.HopSteps) + 1;
        return GorfPath.GetHopHeight(stepInHop, EvilOttoTuning.HopSteps, HopPixels);
    }

    /// <summary>
    ///     Works out the place on the ground the EvilOtto bounces over after one step towards a player: sideways and up or down at once, so that its middle
    ///     comes to the middle of the player. It never goes past them, or into the wall.
    /// </summary>
    /// <param name="position">Its top-left corner now with no hop, in port pixels.</param>
    /// <param name="playerBounds">The player's box.</param>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    internal static IntVector2 GetNextPosition(IntVector2 position, Rectangle playerBounds, Rectangle playfieldBounds)
    {
        var destinationX = playerBounds.Center.X - (CollisionSize.Width / 2);
        var destinationY = playerBounds.Center.Y - (CollisionSize.Height / 2);
        var nextX = position.X + Math.Clamp(destinationX - position.X, -EvilOttoTuning.StepPixels, EvilOttoTuning.StepPixels);
        var nextY = position.Y + Math.Clamp(destinationY - position.Y, -EvilOttoTuning.StepPixels, EvilOttoTuning.StepPixels);

        return new IntVector2(
            Math.Clamp(nextX, playfieldBounds.X, playfieldBounds.Right - CollisionSize.Width),
            Math.Clamp(nextY, playfieldBounds.Y, playfieldBounds.Bottom - CollisionSize.Height));
    }

    /// <summary>Takes one step along the ground towards its player, if they are alive.</summary>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    private void StepTowardsPlayer(Rectangle playfieldBounds)
    {
        if (TargetPlayer.IsAlive())
            _groundPosition = GetNextPosition(_groundPosition, TargetPlayer.GetBounds(), playfieldBounds);
    }

    /// <summary>Puts it above its place on the ground, as high as it is in its hop. A hop never goes into the wall.</summary>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    private void SetPositionInHop(Rectangle playfieldBounds)
    {
        var y = Math.Max(playfieldBounds.Y, _groundPosition.Y - GetHopRisePixels(_hopBeatCount));
        Position = new IntVector2(_groundPosition.X, y);
    }

    /// <summary>Says whether the player it chases is out of the game: dead, with no life left to come back with.</summary>
    private bool IsTargetPlayerOut()
    {
        return TargetPlayer.IsDead() && TargetPlayer.Lives <= 0;
    }

    private void ShowNextAnimationFrameIfDue()
    {
        if (_animationArcadeFrameTimer.Tick(EvilOttoTuning.AnimationIntervalArcadeFrames))
            ShowNextAnimationFrame();
    }

    /// <summary>Moves the animation on to its next frame, and from the last back to the first.</summary>
    private void ShowNextAnimationFrame()
    {
        _animationFrameIndex = (_animationFrameIndex + 1) % _textureSet.EvilOttoAnimationFrameTextures.Length;
    }
}
