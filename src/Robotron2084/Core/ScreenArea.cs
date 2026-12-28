using Microsoft.Xna.Framework;

namespace Robotron2084.Core;

/// <summary>
///     An area of the screen that something is laid out in, measured in arcade pixels and centred on the screen. A position
///     in it, in arcade pixels, becomes a position on the screen, in port pixels. Port only.
/// </summary>
/// <remarks>
///     Whatever is laid out in an area is drawn at <see cref="ScreenSize.PortPixelsPerArcadePixel" /> port pixels an arcade
///     pixel, and the area sits in the middle of the screen whatever size the screen is, so changing
///     <see cref="ScreenSize" /> moves it but never stretches or squashes it. Its edges fall on whole arcade pixels.
/// </remarks>
public sealed record ScreenArea
{
    /// <summary>Makes an area of a size, centred on the screen.</summary>
    /// <param name="widthInArcadePixels">How wide the area is, in arcade pixels.</param>
    /// <param name="heightInArcadePixels">How tall the area is, in arcade pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">The area is empty, or bigger than the screen.</exception>
    public ScreenArea(int widthInArcadePixels, int heightInArcadePixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthInArcadePixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightInArcadePixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(widthInArcadePixels, ScreenSize.WidthInArcadePixels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(heightInArcadePixels, ScreenSize.HeightInArcadePixels);

        WidthInArcadePixels = widthInArcadePixels;
        HeightInArcadePixels = heightInArcadePixels;
    }

    /// <summary>How tall the area is, in arcade pixels.</summary>
    public int HeightInArcadePixels { get; }

    /// <summary>How wide the area is, in arcade pixels.</summary>
    public int WidthInArcadePixels { get; }

    /// <summary>Where the area is on the screen, in port pixels.</summary>
    public Rectangle GetPortBounds()
    {
        return ToPortRectangle(new Rectangle(0, 0, WidthInArcadePixels, HeightInArcadePixels));
    }

    /// <summary>Turns an area in the area, in arcade pixels, into the same area on the screen, in port pixels.</summary>
    /// <param name="arcadeArea">The area, in arcade pixels from the area's top-left corner.</param>
    public Rectangle ToPortRectangle(Rectangle arcadeArea)
    {
        return new Rectangle(ToPortX(arcadeArea.X), ToPortY(arcadeArea.Y), ScreenSize.ToPortPixelsFromArcadePixels(arcadeArea.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeArea.Height));
    }

    /// <summary>Turns a column in the area, in arcade pixels, into a column on the screen, in port pixels.</summary>
    /// <param name="arcadeX">The column, in arcade pixels from the area's left edge.</param>
    public int ToPortX(int arcadeX)
    {
        return ScreenSize.ToPortPixelsFromArcadePixels(GetLeftInArcadePixels() + arcadeX);
    }

    /// <summary>Turns a row in the area, in arcade pixels, into a row on the screen, in port pixels.</summary>
    /// <param name="arcadeY">The row, in arcade pixels from the area's top edge.</param>
    public int ToPortY(int arcadeY)
    {
        return ScreenSize.ToPortPixelsFromArcadePixels(GetTopInArcadePixels() + arcadeY);
    }

    /// <summary>How far the area's left edge is from the screen's, in arcade pixels.</summary>
    private int GetLeftInArcadePixels()
    {
        return (ScreenSize.WidthInArcadePixels - WidthInArcadePixels) / 2;
    }

    /// <summary>How far the area's top edge is from the screen's, in arcade pixels.</summary>
    private int GetTopInArcadePixels()
    {
        return (ScreenSize.HeightInArcadePixels - HeightInArcadePixels) / 2;
    }
}
