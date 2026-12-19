using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Entities;
using Robotron2084.Playfield;

namespace Robotron2084.Tests;

/// <summary>
///     Moves on and draws nothing. Enough to build the field's lists for a test that only asks them questions, never
///     enough to update or draw them.
/// </summary>
internal sealed class NoEntityUpdateAndDraw : IEntityUpdateAndDraw
{
    /// <summary>Does nothing.</summary>
    /// <param name="entity">Ignored.</param>
    /// <param name="gameTime">Ignored.</param>
    public void UpdateEntity(IEntity entity, GameTime gameTime)
    {
    }

    /// <summary>Does nothing.</summary>
    /// <param name="entity">Ignored.</param>
    /// <param name="spriteBatch">Ignored.</param>
    public void DrawEntity(IEntity entity, SpriteBatch spriteBatch)
    {
    }
}
