using Robotron2084.Entities.Players;
using Robotron2084.Graphics;

namespace Robotron2084.Entities.Collisions;

/// <summary>
///     Two things are touching when their sprites share a lit pixel, as in the arcade. Something with no sprite of
///     its own is tested by its box.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRS22.ASM</c> <c>COL0V</c> (reached through the <c>COL0</c> vector), which walks the
///             two sprites' bytes and skips a zero byte as see-through (notes §118)
///         </item>
///         <item>Disassembly: the fixed block at <c>$D85C</c></item>
///     </list>
///     The cruise missile and the hunter killer's laser have no sprite of their own: they are drawn as solid pixels, so
///     their boxes are used.
/// </remarks>
public sealed class PixelContactTestStrategy : IContactTestStrategy
{
    private readonly BoxContactTestStrategy _boxContactTestStrategy = new();
    private readonly IPixelCollision _pixelCollision;

    /// <summary>Makes the test from the sprite shapes it will compare.</summary>
    /// <param name="pixelCollision">Supplies each entity's sprite shape and compares two of them.</param>
    public PixelContactTestStrategy(IPixelCollision pixelCollision)
    {
        _pixelCollision = pixelCollision;
    }

    /// <inheritdoc />
    /// <remarks>
    ///     The first entity is the one doing the touching. Anything but a player touches the second one's collision mask, if it
    ///     has one; a player touches the sprite it is showing.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRS22.ASM</c> <c>COL0V</c>.</item>
    ///         <item>Disassembly: <c>$D7F0</c> (<c>TST $48</c>: is it the player?) to <c>$D7FA</c>.</item>
    ///     </list>
    /// </remarks>
    public bool Touches(IEntity firstEntity, IEntity secondEntity)
    {
        var secondShape = firstEntity is Player ? _pixelCollision.GetShape(secondEntity) : _pixelCollision.GetCollisionMaskShape(secondEntity);
        if (_pixelCollision.GetShape(firstEntity) is { } shapeA && secondShape is { } shapeB)
            return _pixelCollision.Overlaps(shapeA, shapeB);

        return _boxContactTestStrategy.Touches(firstEntity, secondEntity);
    }
}
