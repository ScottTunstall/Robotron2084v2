using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.Entities.StripEffects;

/// <summary>How a <see cref="StripEffect" /> is drawn: where it gets the animation frame the strips are cut from, and who draws each strip.</summary>
public sealed record StripEffectDrawingParams
{
    /// <summary>Makes the description of how an effect is drawn.</summary>
    /// <param name="getAnimationFrame">Gets the animation frame the strips are cut from.</param>
    /// <param name="stripDrawer">
    ///     Draws a strip the way the thing that is exploding or appearing draws itself, or null to draw the strip in the
    ///     animation frame's own colours.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="getAnimationFrame" /> is null.</exception>
    public StripEffectDrawingParams(Func<Texture2D> getAnimationFrame, IStripDrawer? stripDrawer = null)
    {
        ArgumentNullException.ThrowIfNull(getAnimationFrame);

        GetAnimationFrame = getAnimationFrame;
        StripDrawer = stripDrawer;
    }

    /// <summary>Gets the animation frame the strips are cut from.</summary>
    public Func<Texture2D> GetAnimationFrame { get; }

    /// <summary>Draws each strip, or is null to draw the strip in the animation frame's own colours.</summary>
    public IStripDrawer? StripDrawer { get; }
}
