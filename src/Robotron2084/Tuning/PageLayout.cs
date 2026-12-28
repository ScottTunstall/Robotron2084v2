using Robotron2084.Core;

namespace Robotron2084.Tuning;

/// <summary>
///     Where the port's own pages sit: the title page, the menus and the developer pages are each laid out in arcade pixels
///     on <see cref="Page" />, centred on the screen, so they keep their shape whatever size the screen is. Port only.
/// </summary>
public static class PageLayout
{
    /// <summary>How tall a page is, in arcade pixels.</summary>
    public const int PageHeight = 200;

    /// <summary>How wide a page is, in arcade pixels.</summary>
    public const int PageWidth = 320;

    /// <summary>The page every port page is laid out on, centred on the screen.</summary>
    public static ScreenArea Page { get; } = new(PageWidth, PageHeight);

    /// <summary>A column on a page, in arcade pixels, on the screen, in port pixels.</summary>
    /// <param name="arcadeX">The column, in arcade pixels from the page's left edge.</param>
    public static int ToPortX(int arcadeX)
    {
        return Page.ToPortX(arcadeX);
    }

    /// <summary>A row on a page, in arcade pixels, on the screen, in port pixels.</summary>
    /// <param name="arcadeY">The row, in arcade pixels from the page's top edge.</param>
    public static int ToPortY(int arcadeY)
    {
        return Page.ToPortY(arcadeY);
    }
}
