using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.Entities.Collisions;

/// <summary>
///     Something that is tested for contact by one fixed sprite, its collision mask, whatever animation frame it is showing.
///     The player is the exception: a player touches the frame that is showing.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRS22.ASM</c> <c>COL0V</c>, which looks for a mask on the object before it uses the object's picture.</item>
///         <item>Disassembly: <c>$D7F4</c>, which reads the mask from offset <c>$16</c> of the object.</item>
///     </list>
/// </remarks>
public interface ICollisionMaskSource
{
    /// <summary>The sprite whose pixels everything but the player touches.</summary>
    Texture2D GetCollisionMaskTexture();
}
