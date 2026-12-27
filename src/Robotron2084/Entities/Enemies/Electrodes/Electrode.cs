using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>
///     An electrode is a spiky pillar standing in the playfield. It cannot move, but it shrivels up and disappears
///     when something destroys it.
/// </summary>
/// <seealso cref="PlayField" />
/// <remarks>
///     It has no <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_shrivelArcadeFrameTimer" /> times each stage of its shrivelling.
///     <list type="bullet">
///         <item>Original source: <c>RRP8.ASM</c>, routine <c>PSTKIL</c> (hands off to <c>PKPROC</c>)</item>
///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$3AE0</c> (<c>ELECTRODE_DEATH</c>)</item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Electrode" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public class Electrode : IEntity, IAnimationFrameSource, IRemovable
{
    /// <summary>How long each shrivel animation frame is shown for.</summary>
    internal static readonly ImmutableArray<int> ShrivelIntervalArcadeFrames = [6, 3, 2];

    /// <summary>
    ///     How big the electrode is, in port pixels. It is the size of its sprite.
    /// </summary>
    private readonly (int Width, int Height) _collisionSize;

    private readonly IGameEvents _gameEvents;
    private readonly IntVector2 _position;
    private readonly ArcadeFrameTimer _shrivelArcadeFrameTimer = new();
    private readonly TextureSet _textureSet;
    private readonly int _variant;
    private readonly int _wave;
    private int _shrivelStep;

    /// <summary>Makes an electrode of the shape the arcade has on the given wave.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="gameEvents">Where the electrode announces what happens to it.</param>
    /// <param name="position">Where the electrode's top-left corner is.</param>
    /// <param name="wave">The wave number. It decides which shape of electrode is drawn, and in which palette index.</param>
    public Electrode(TextureSet textureSet, IGameEvents gameEvents, IntVector2 position, int wave = 1)
        : this(textureSet, gameEvents, position, wave, WavePaletteTables.GetElectrodeVariant(wave))
    {
    }

    /// <summary>Makes an electrode of any shape.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="gameEvents">Where the electrode announces what happens to it.</param>
    /// <param name="position">Where the electrode's top-left corner is.</param>
    /// <param name="wave">The wave number. It decides which palette index the electrode is drawn in.</param>
    /// <param name="variant">Which of the arcade's shapes it is, from 0.</param>
    public Electrode(TextureSet textureSet, IGameEvents gameEvents, IntVector2 position, int wave, int variant)
        : this(textureSet, gameEvents, position, wave, GetArcadeCollisionSize(variant))
    {
        _variant = variant;
    }

    /// <summary>Makes an electrode of a size of its own, whatever the wave's shape is.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="gameEvents">Where the electrode announces what happens to it.</param>
    /// <param name="position">Where the electrode's top-left corner is.</param>
    /// <param name="wave">The wave number.</param>
    /// <param name="arcadeCollisionSize">How big it is, in arcade pixels.</param>
    protected Electrode(TextureSet textureSet, IGameEvents gameEvents, IntVector2 position, int wave, (int Width, int Height) arcadeCollisionSize)
    {
        _textureSet = textureSet;
        _gameEvents = gameEvents;
        _position = position;
        _wave = wave;
        _collisionSize = (ScreenSize.ToPortPixelsFromArcadePixels(arcadeCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeCollisionSize.Height));
    }

    /// <summary>Alive until something kills it, then Dying while it shrivels.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the electrode's top-left corner is. An electrode never moves.</summary>
    public IntVector2 Position => _position;

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see> of the shrivelling. Each shrivel animation frame is shown for its own length of time, and after
    ///     the last one the electrode is gone.
    /// </summary>
    /// <param name="gameTime">Not used. The electrode counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">Not used.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsDying())
            return;

        if (!_shrivelArcadeFrameTimer.Tick(ShrivelIntervalArcadeFrames[_shrivelStep]))
            return;

        _shrivelStep++;
        if (_shrivelStep >= ShrivelIntervalArcadeFrames.Length)
            LifeState = EntityLifeState.Dead;
    }

    /// <summary>Draws the electrode's animation frame as a shape filled with one colour, from this wave's palette index.</summary>
    /// <param name="spriteBatch">What the electrode is drawn with.</param>
    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (this.IsDead())
            return;

        _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(),
            _textureSet.BlitterDraw.GetPaletteIndexColour(GetTintPaletteIndex()));
    }

    /// <summary>The box the electrode takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, _collisionSize.Width, _collisionSize.Height);
    }

    /// <summary>The animation frame the electrode is showing: its normal one, or one of the shrivel ones while it is dying.</summary>
    public virtual Texture2D GetCurrentAnimationFrameTexture()
    {
        var baseFrame = GetVariantIndex() * WavePaletteTables.ElectrodeAnimationFramesPerVariant;
        return _textureSet.ElectrodeAnimationFrameTextures[baseFrame + GetAnimationFrameStep()];
    }

    /// <summary>Starts the electrode shrivelling. It does nothing if the electrode is not alive.</summary>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dying;
        _shrivelStep = 0;
        _shrivelArcadeFrameTimer.Restart(); // The first shrivel animation frame is shown for its full time (notes §52).
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Electrode));
    }

    /// <summary>Gets how big a shape of electrode is, in arcade pixels. Each shape has its own size.</summary>
    /// <param name="variant">Which of the arcade's shapes it is, from 0.</param>
    /// <returns>The width and the height, in arcade pixels.</returns>
    /// <remarks>
    ///     The "2084" electrode is wider and shorter than the rest.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRP8.ASM</c>, the images from <c>PSTP1V</c> on (the source calls electrodes posts), where
    ///             each image starts with its width and height, for example <c>PSP1A</c>.
    ///         </item>
    ///         <item>
    ///             Disassembly: the arcade takes the size from the shape's own animation frame (<c>$3B05</c> onwards).
    ///         </item>
    ///     </list>
    /// </remarks>
    internal static (int Width, int Height) GetArcadeCollisionSize(int variant)
    {
        return CollisionSizes.ElectrodeCollisionSizeByVariant[variant];
    }

    /// <summary>Which of its shape's animation frames the electrode is showing: 0 until it begins to shrink, then 1 and 2.</summary>
    protected int GetAnimationFrameStep()
    {
        return this.IsDying() ? _shrivelStep : 0;
    }

    /// <summary>The palette index the electrode is drawn in on this wave. It may be a palette index whose colour keeps changing.</summary>
    internal int GetTintPaletteIndex()
    {
        return WavePaletteTables.GetElectrodePaletteIndex(_wave);
    }

    /// <summary>Which of the arcade's shapes is drawn, from 0.</summary>
    /// <remarks>The arcade gives names to only the first four shapes. Its own table goes through 9 shapes in every 10 waves.</remarks>
    internal int GetVariantIndex()
    {
        return _variant;
    }
}
