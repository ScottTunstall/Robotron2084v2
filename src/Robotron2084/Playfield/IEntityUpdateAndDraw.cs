using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Entities;

namespace Robotron2084.Playfield;

/// <summary>Moves on and draws one entity at a time, holding back any that may not move or be seen yet.</summary>
public interface IEntityUpdateAndDraw
{
    /// <summary>Moves an entity on by one tick, unless it may not move yet.</summary>
    /// <param name="entity">The entity to move on.</param>
    /// <param name="gameTime">The time for this tick.</param>
    void UpdateEntity(IEntity entity, GameTime gameTime);

    /// <summary>Draws an entity, unless it may not be seen yet.</summary>
    /// <param name="entity">The entity to draw.</param>
    /// <param name="spriteBatch">The batch to draw into.</param>
    void DrawEntity(IEntity entity, SpriteBatch spriteBatch);
}
