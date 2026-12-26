using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>
///     An electrode that nothing can destroy. It does not hurt a player who walks into it: it only stands in the way of the
///     players and the family. A laser that hits it is used up. Port only.
/// </summary>
public sealed class IndestructibleElectrode : IEntity, IAnimationFrameSource
{
    private readonly IndestructibleElectrodeTypeRow _electrodeTypeRow;
    private readonly TextureSet _textureSet;

    /// <summary>Makes an indestructible electrode.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="position">Where its top-left corner is.</param>
    /// <param name="electrodeTypeRow">The type, which decides its sprite and its size.</param>
    public IndestructibleElectrode(TextureSet textureSet, IntVector2 position, IndestructibleElectrodeTypeRow electrodeTypeRow)
    {
        _textureSet = textureSet;
        _electrodeTypeRow = electrodeTypeRow;
        Position = position;
    }

    /// <summary>Always alive: nothing can destroy it.</summary>
    public EntityLifeState LifeState => EntityLifeState.Alive;

    /// <summary>Where its top-left corner is. It never moves.</summary>
    public IntVector2 Position { get; }

    /// <summary>Does nothing: it neither moves nor changes.</summary>
    /// <param name="gameTime">Not used.</param>
    /// <param name="playField">Not used.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
    }

    /// <summary>Draws the electrode in its sprite's own colours.</summary>
    /// <param name="spriteBatch">What the electrode is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the electrode takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        var (width, height) = _electrodeTypeRow.CollisionSize;
        return new Rectangle(Position.X, Position.Y, ScreenSize.ToPortPixelsFromArcadePixels(width), ScreenSize.ToPortPixelsFromArcadePixels(height));
    }

    /// <summary>The electrode's only animation frame.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.IndestructibleElectrodeTextures[_electrodeTypeRow.ElectrodeType];
    }
}
