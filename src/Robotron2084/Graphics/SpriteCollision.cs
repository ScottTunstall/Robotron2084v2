using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     Pixel-perfect contact over the loaded texture set (notes §118): each sprite's opaque-pixel mask is
///     derived from its texture the first time it is asked for and kept, because a sprite never changes
///     shape — only which sprite an entity is showing does.
/// </summary>
public sealed class SpriteCollision : IPixelCollision
{
    private readonly Dictionary<Texture2D, SpriteMask> _masks = [];

    /// <inheritdoc />
    public SpriteShape? GetShape(IEntity entity)
    {
        if (entity is not IAnimationFrameSource animationFrameSource)
            return null;

        return CreateShape(entity, animationFrameSource.GetCurrentAnimationFrameTexture());
    }

    /// <inheritdoc />
    public SpriteShape? GetCollisionMaskShape(IEntity entity)
    {
        if (entity is ICollisionMaskSource collisionMaskSource)
            return CreateShape(entity, collisionMaskSource.GetCollisionMaskTexture());

        return GetShape(entity);
    }

    /// <inheritdoc />
    public bool Overlaps(SpriteShape a, SpriteShape b)
    {
        return SpriteMask.Overlaps(a.SpriteMask, a.DrawnBounds, b.SpriteMask, b.DrawnBounds);
    }

    private SpriteShape CreateShape(IEntity entity, Texture2D texture)
    {
        return new SpriteShape(GetMask(texture), BlitterDraw.GetDrawnBounds(entity.GetBounds(), texture));
    }

    private SpriteMask GetMask(Texture2D animationFrameTexture)
    {
        if (!_masks.TryGetValue(animationFrameTexture, out var mask))
        {
            mask = SpriteMask.CreateFromTexture(animationFrameTexture);
            _masks[animationFrameTexture] = mask;
        }

        return mask;
    }
}
