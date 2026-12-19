using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics;

namespace Robotron2084.Entities.ScoreBursts;

/// <summary>How a <see cref="ScoreBurst" /> looks: the sprites it is drawn from and the palette indices it is drawn in.</summary>
public sealed record ScoreBurstDisplayParams
{
    /// <summary>Makes the description of a burst's look. The points sprite is not checked, because the headless test sprite set has none to give.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="animationFrameTextures">The dead enemy's animation frames, which the burst is drawn from.</param>
    /// <param name="pointsTexture">The sprite of the points number.</param>
    /// <param name="burstPaletteIndex">The palette index the burst is drawn in.</param>
    /// <param name="pointsPaletteIndex">The palette index the points are drawn in.</param>
    /// <exception cref="ArgumentNullException">The texture set or the animation frames are null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A palette index is negative.</exception>
    public ScoreBurstDisplayParams(TextureSet textureSet, Texture2D[] animationFrameTextures, Texture2D pointsTexture,
        int burstPaletteIndex, int pointsPaletteIndex)
    {
        ArgumentNullException.ThrowIfNull(textureSet);
        ArgumentNullException.ThrowIfNull(animationFrameTextures);
        ArgumentOutOfRangeException.ThrowIfNegative(burstPaletteIndex);
        ArgumentOutOfRangeException.ThrowIfNegative(pointsPaletteIndex);

        TextureSet = textureSet;
        AnimationFrameTextures = animationFrameTextures;
        PointsTexture = pointsTexture;
        BurstPaletteIndex = burstPaletteIndex;
        PointsPaletteIndex = pointsPaletteIndex;
    }

    /// <summary>The dead enemy's animation frames, which the burst is drawn from.</summary>
    public Texture2D[] AnimationFrameTextures { get; }

    /// <summary>The palette index the burst is drawn in.</summary>
    public int BurstPaletteIndex { get; }

    /// <summary>The palette index the points are drawn in.</summary>
    public int PointsPaletteIndex { get; }

    /// <summary>The sprite of the points number.</summary>
    public Texture2D PointsTexture { get; }

    /// <summary>The shared texture set.</summary>
    public TextureSet TextureSet { get; }
}
