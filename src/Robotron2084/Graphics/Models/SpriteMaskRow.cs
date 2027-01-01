namespace Robotron2084.Graphics.Models;

/// <summary>One row of a sprite's mask, and where on the screen it is drawn.</summary>
/// <param name="SpriteMask">The sprite's mask.</param>
/// <param name="Row">The row, counting from 0 at the top of the sprite.</param>
/// <param name="DrawnLeft">How far across the screen the sprite's left edge is, in port pixels.</param>
/// <param name="CellSize">How many port pixels wide one of the sprite's own pixels is drawn.</param>
internal readonly record struct SpriteMaskRow(SpriteMask SpriteMask, int Row, int DrawnLeft, int CellSize)
{
    /// <summary>Says whether the sprite is solid at a place on the row.</summary>
    /// <param name="screenX">How far across the screen the place is, in port pixels. It must be inside the sprite's box.</param>
    public bool IsOpaqueAt(int screenX)
    {
        return SpriteMask.IsOpaque((screenX - DrawnLeft) / CellSize, Row);
    }
}
