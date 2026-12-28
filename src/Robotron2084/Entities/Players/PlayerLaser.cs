using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Players;

/// <summary>The player's laser shot: a straight bolt that flies until it hits a wall or a robot, then vanishes.</summary>
/// <seealso cref="LaserSlots" />
/// <remarks>
///     It has no <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> and no timer.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c>, routine <c>LTAB</c> (the table of laser sprites:
///             <c>LLPC</c>/<c>ULPC</c>/<c>DLLPC</c>/<c>ULLPC</c>)
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$3237</c> (<c>LASER_DESCRIPTOR TABLE</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.PlayerLaserDestroyed" /> to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class PlayerLaser : IEntity, IAnimationFrameSource, IRemovable
{
    private readonly IContactTestStrategy _contactTestStrategy;
    private readonly IGameEvents _gameEvents;

    /// <summary>Times the laser's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    /// <summary>How big the laser is, in port pixels: the size of its picture, which depends on the way it flies.</summary>
    private readonly (int Width, int Height) _size;

    private readonly TextureSet _textureSet;
    private IntVector2 _position;

    /// <summary>Makes a laser that flies in the given direction.</summary>
    /// <param name="entityParams">What every entity shares: the sprites, where the laser announces what happens to it, and how it tells whether it touches something.</param>
    /// <param name="position">Where it starts. The player works this out from the way it is fired.</param>
    /// <param name="direction">The way it flies. This never changes.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityParams" /> is null.</exception>
    public PlayerLaser(EntityParams entityParams, IntVector2 position, Direction8 direction)
    {
        ArgumentNullException.ThrowIfNull(entityParams);

        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _contactTestStrategy = entityParams.ContactTestStrategy;
        _position = position;
        Direction = direction;
        _size = GetSize(direction);
    }

    /// <summary>The way the laser flies. It never changes.</summary>
    public Direction8 Direction { get; }

    /// <summary>Alive until it reaches the wall or hits something. Then it is dead at once.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the top-left corner of the laser's box is.</summary>
    public IntVector2 Position => _position;

    /// <summary>Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. The laser flies one step the way it is going when it is time to, and dies if it reaches the wall.</summary>
    /// <param name="gameTime">Not used. The laser counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield. It tells the laser when it has reached the wall, and makes the flash there.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c>, routine <c>LASDIE</c>, where a laser dies at the wall</item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>LASER_HIT_WALL</c> (<c>$3389</c>)</item>
    ///     </list>
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive() || !_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            return;

        // The wall is checked along the whole of this move, not just where the laser ends up. Otherwise a laser could jump right over the wall.
        var boundsBeforeMove = GetBounds();
        _position += Direction.ToIntVector() * PlayerTuning.LaserSpeed;
        if (playField.HitsWall(Rectangle.Union(boundsBeforeMove, GetBounds())))
        {
            // The laser stops at the wall and leaves a short flash there (ROM: RRG23 LASDIE).
            playField.SpawnLaserWallFlare(boundsBeforeMove, Direction);
            Kill();
        }
    }

    /// <summary>Draws the sprite for the way this laser is flying.</summary>
    /// <param name="spriteBatch">What the laser is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        // The laser's palette index keeps changing colour, so the whole laser flashes.
        _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(),
            _textureSet.BlitterDraw.GetPaletteIndexColour(PlayerTuning.LaserPaletteIndex));
    }

    /// <summary>The box the laser takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, _size.Width, _size.Height);
    }

    /// <summary>The sprite for the way this laser is flying.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>The arcade has four laser sprites (notes §19).</item>
    ///         <item>Original source: <c>RRG23.ASM</c> <c>LTAB</c></item>
    ///         <item>Disassembly: the four laser sprites from <c>$35C1</c> to <c>$35DC</c></item>
    ///     </list>
    /// </remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return Direction switch
        {
            Direction8.Left or Direction8.Right => _textureSet.LaserBarTexture,
            Direction8.Up or Direction8.Down => _textureSet.LaserColumnTexture,
            Direction8.UpLeft or Direction8.DownRight => _textureSet.LaserDiagonalMainTexture,
            Direction8.DownLeft or Direction8.UpRight => _textureSet.LaserDiagonalAntiTexture,
            _ => throw new InvalidOperationException($"Unexpected laser direction {Direction}")
        };
    }

    /// <summary>Kills the laser at once, which frees its slot for a new laser.</summary>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.PlayerLaserDestroyed, Position));
    }

    /// <summary>
    ///     Finds the first player a brain is holding that this laser touches (port only, notes §158). The laser's own player
    ///     is not passed in.
    /// </summary>
    /// <param name="players">The players it may hit.</param>
    /// <returns>The hit, or null when the laser touches no player a brain holds.</returns>
    internal LaserHitHeldPlayerResult? GetHeldPlayerHit(PlayerList players)
    {
        for (var index = 0; index < players.Count; index++)
        {
            var player = players[index];
            if (player.IsBeingReprogrammed && _contactTestStrategy.Touches(this, player))
                return new LaserHitHeldPlayerResult(this, player);
        }

        return null;
    }

    /// <summary>Finds the first living enemy of one kind that this laser touches.</summary>
    /// <param name="enemyKindRow">The kind to look for.</param>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>The hit, or null when the laser touches no living enemy of that kind.</returns>
    internal LaserHitResult? GetHit(EnemyKindRow enemyKindRow, PlayfieldEntities playfieldEntities)
    {
        if (playfieldEntities.GetFirstAliveTouching(enemyKindRow.Kind, this, _contactTestStrategy) is not { } targetEntity)
            return null;

        return new LaserHitResult(this, targetEntity, enemyKindRow);
    }

    /// <summary>Works out how big a laser is.</summary>
    /// <param name="direction">The way it flies.</param>
    /// <returns>How wide and how tall it is, in port pixels.</returns>
    private static (int Width, int Height) GetSize(Direction8 direction)
    {
        var (width, height) = direction switch
        {
            Direction8.Left or Direction8.Right => CollisionSizes.LaserSidewaysSize,
            Direction8.Up or Direction8.Down => CollisionSizes.LaserUpAndDownSize,
            _ => CollisionSizes.LaserDiagonalSize
        };
        return (ScreenSize.ToPortPixelsFromArcadePixels(width), ScreenSize.ToPortPixelsFromArcadePixels(height));
    }
}
