using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.Graphics;

/// <summary>Something that moves behind a page, drawn before anything else on it. Port only.</summary>
public interface IPageBackground
{
    /// <summary>Draws it, behind everything else on the page.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that draws solid rectangles.</param>
    void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw);

    /// <summary>Moves on by one port tick.</summary>
    void Update();
}
