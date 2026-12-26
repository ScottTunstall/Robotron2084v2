using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>An electrode with a Christmas look. Port only (notes §168).</summary>
/// <remarks>
///     It does everything an electrode does. Only its look is different: it has animation frames of its own, drawn in their own
///     colours, and it is the size of those on every wave. When it is destroyed it shrivels in the same time as any other
///     electrode.
/// </remarks>
public abstract class XmasElectrode : Electrode
{
    private readonly Texture2D[] _animationFrameTextures;
    private readonly TextureSet _textureSet;

    /// <summary>Makes a Christmas electrode for the given wave.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="gameEvents">Where the electrode announces what happens to it.</param>
    /// <param name="position">Where the electrode's top-left corner is.</param>
    /// <param name="wave">The wave number.</param>
    /// <param name="animationFrameTextures">Its full shape, then the smaller ones it shows while it shrivels.</param>
    protected XmasElectrode(TextureSet textureSet, IGameEvents gameEvents, IntVector2 position, int wave, Texture2D[] animationFrameTextures)
        : base(textureSet, gameEvents, position, wave, CollisionSizes.XmasElectrodeCollisionSize)
    {
        _textureSet = textureSet;
        _animationFrameTextures = animationFrameTextures;
    }

    /// <summary>Draws the electrode in its own colours.</summary>
    /// <param name="spriteBatch">What the electrode is drawn with.</param>
    public override void Draw(SpriteBatch spriteBatch)
    {
        if (this.IsDead())
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The animation frame the electrode is showing: its full shape, or one of the smaller ones while it shrivels.</summary>
    public override Texture2D GetCurrentAnimationFrameTexture()
    {
        return _animationFrameTextures[GetAnimationFrameStep()];
    }
}
