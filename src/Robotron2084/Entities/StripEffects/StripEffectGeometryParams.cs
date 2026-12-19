using Microsoft.Xna.Framework;

namespace Robotron2084.Entities.StripEffects;

/// <summary>Where a <see cref="StripEffect" /> is: the box its sprite is drawn in, where strips may be drawn, which strip the others centre on, and what box it follows.</summary>
public sealed record StripEffectGeometryParams
{
    /// <summary>Makes the description of where an effect is.</summary>
    /// <param name="bounds">The box the sprite is drawn in.</param>
    /// <param name="clip">The inside of the playfield. A strip outside it is not drawn.</param>
    /// <param name="getCentreStripIndex">
    ///     Works out which strip the others close in on or fly away from. It is given how many strips the sprite has, and
    ///     gives back a strip counted from the top or the left. If it is null, the middle strip is used.
    /// </param>
    /// <param name="getFollowedBounds">
    ///     Gets the box of the thing that is appearing, so that the appear can stay with it. It is null when the effect stays
    ///     where it started.
    /// </param>
    public StripEffectGeometryParams(Rectangle bounds, StripClip clip, Func<int, int>? getCentreStripIndex = null,
        Func<Rectangle>? getFollowedBounds = null)
    {
        Bounds = bounds;
        Clip = clip;
        GetCentreStripIndex = getCentreStripIndex;
        GetFollowedBounds = getFollowedBounds;
    }

    /// <summary>The box the sprite is drawn in.</summary>
    public Rectangle Bounds { get; }

    /// <summary>The inside of the playfield. A strip outside it is not drawn.</summary>
    public StripClip Clip { get; }

    /// <summary>Works out which strip the others close in on or fly away from, or null for the middle strip.</summary>
    public Func<int, int>? GetCentreStripIndex { get; }

    /// <summary>Gets the box of the thing that is appearing, or is null when the effect stays where it started.</summary>
    public Func<Rectangle>? GetFollowedBounds { get; }
}
