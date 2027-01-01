using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     A sprite's opaque pixels, one flag per pixel in the sprite's own grid — the shape a pixel-perfect
///     contact test compares (notes §118).
/// </summary>
/// <remarks>
///     ROM: the collision routine at $D85C walks two objects' sprite bytes and treats a zero byte as
///     transparent — <c>LDA B,U / BEQ $D88C</c>, the disassembly's own comment being "if 0 then consider
///     these pixels as transparent, do not use in collision detection". It works a BYTE (two pixels) at a
///     time because the arcade's screen buffer is four bits per pixel; the port keeps the transparency rule
///     and drops the packing, as plan.md requires (4bpp storage is not modelled), so one cell here is one
///     sprite pixel.
/// </remarks>
public sealed class SpriteMask
{
    private readonly bool[] _opaquePixels;

    private SpriteMask(int width, int height, bool[] opaquePixels)
    {
        Width = width;
        Height = height;
        _opaquePixels = opaquePixels;
    }

    /// <summary>The sprite's height in pixels.</summary>
    public int Height { get; }

    /// <summary>The sprite's width in pixels.</summary>
    public int Width { get; }

    /// <summary>Builds a mask from the pixels that are set — the way a test states a shape by hand.</summary>
    /// <param name="width">The sprite's width in pixels.</param>
    /// <param name="height">The sprite's height in pixels.</param>
    /// <param name="opaquePixels">The opaque pixels, in the sprite's own grid.</param>
    public static SpriteMask CreateFromPixels(int width, int height, IEnumerable<(int X, int Y)> opaquePixels)
    {
        var isOpaque = new bool[width * height];
        foreach (var (x, y) in opaquePixels)
            isOpaque[(y * width) + x] = true;

        return new SpriteMask(width, height, isOpaque);
    }

    /// <summary>Makes a mask from a sprite: every pixel that is not see-through counts as solid.</summary>
    /// <param name="texture">The sprite the mask is made for, which is usually one animation frame of a character.</param>
    public static SpriteMask CreateFromTexture(Texture2D texture)
    {
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);

        var isOpaque = new bool[pixels.Length];
        for (var pixel = 0; pixel < pixels.Length; pixel++)
            isOpaque[pixel] = pixels[pixel].A != 0;

        return new SpriteMask(texture.Width, texture.Height, isOpaque);
    }

    /// <summary>
    ///     True when the two sprites cover a common screen pixel. Each mask is placed by the rectangle its
    ///     sprite is DRAWN in — <see cref="BlitterDraw.GetDrawnBounds" /> is the one definition of that
    ///     placement, so the collision follows the sprite wherever the drawer puts it — and one sprite pixel
    ///     covers a square of screen pixels (the render scale).
    ///     The cheap test comes first and the pixel walk only ever runs over the band the two sprites share.
    ///     The DRAWN rectangles are the right thing to reject on, not the collision boxes: several sprites are
    ///     drawn larger than the box that centres them (the spark is 8x7 sprite in a 4x4 box, the laser 6x6 in the
    ///     same, the tank's birth frames bigger still), so a box-only rejection would drop the near misses the
    ///     arcade counts.
    /// </summary>
    /// <param name="firstSpriteMask">The first sprite's mask.</param>
    /// <param name="firstDrawnBounds">The rectangle <paramref name="firstSpriteMask" /> is drawn in, in screen pixels.</param>
    /// <param name="secondSpriteMask">The second sprite's mask.</param>
    /// <param name="secondDrawnBounds">The rectangle <paramref name="secondSpriteMask" /> is drawn in, in screen pixels.</param>
    public static bool Overlaps(SpriteMask firstSpriteMask, Rectangle firstDrawnBounds, SpriteMask secondSpriteMask, Rectangle secondDrawnBounds)
    {
        var (left, top, right, bottom) = GetSharedScreenEdges(firstDrawnBounds, secondDrawnBounds);
        if (left >= right || top >= bottom)
            return false;

        var cell = firstDrawnBounds.Width / firstSpriteMask.Width;
        for (var y = top; y < bottom; y++)
        {
            var firstRow = new SpriteMaskRow(firstSpriteMask, (y - firstDrawnBounds.Y) / cell, firstDrawnBounds.X, cell);
            var secondRow = new SpriteMaskRow(secondSpriteMask, (y - secondDrawnBounds.Y) / cell, secondDrawnBounds.X, cell);
            if (HasSharedPixel(firstRow, secondRow, left, right))
                return true;
        }

        return false;
    }

    /// <summary>True when the sprite has an opaque pixel at (x, y); false outside the sprite.</summary>
    /// <param name="x">Pixel column, from the sprite's left edge.</param>
    /// <param name="y">Pixel row, from the sprite's top edge.</param>
    public bool IsOpaque(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Width && y < Height && _opaquePixels[(y * Width) + x];
    }

    /// <summary>Says whether two sprites are both solid anywhere along one row of the screen.</summary>
    /// <param name="first">The first sprite's row.</param>
    /// <param name="second">The second sprite's row.</param>
    /// <param name="left">Where the part that both sprites cover starts.</param>
    /// <param name="right">Where that part ends. This column is not looked at.</param>
    private static bool HasSharedPixel(SpriteMaskRow first, SpriteMaskRow second, int left, int right)
    {
        for (var x = left; x < right; x++)
        {
            if (first.IsOpaqueAt(x) && second.IsOpaqueAt(x))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Gets the left, top, right and bottom edges of the screen pixels both drawn rectangles cover. When they miss,
    ///     left is not less than right, or top is not less than bottom.
    /// </summary>
    private static (int Left, int Top, int Right, int Bottom) GetSharedScreenEdges(Rectangle a, Rectangle b)
    {
        return (Math.Max(a.Left, b.Left), Math.Max(a.Top, b.Top), Math.Min(a.Right, b.Right),
            Math.Min(a.Bottom, b.Bottom));
    }
}
