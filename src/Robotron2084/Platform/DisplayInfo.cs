using Microsoft.Xna.Framework;

namespace Robotron2084.Platform;

/// <summary>The desktop's geometry in pixels: the work area and the monitor's resolution.</summary>
/// <remarks>
///     Port-only. MonoGame 3.8.5 exposes no screen-bounds API, so both are asked of SDL. SDL can answer only once
///     the game object has been made, because that is what starts it.
/// </remarks>
public static class DisplayInfo
{
    /// <summary>The primary monitor's resolution in pixels.</summary>
    /// <returns>The resolution, or 1 by 1 when it cannot be read.</returns>
    /// <remarks>Full screen sets the backbuffer to this, so the game runs at the desktop's own mode.</remarks>
    public static Point GetDesktopResolution()
    {
        if (Sdl.GetDesktopDisplayMode(Sdl.PrimaryDisplayIndex, out var sdlDisplayMode) != Sdl.Success)
            return new Point(1, 1);

        return new Point(sdlDisplayMode.Width, sdlDisplayMode.Height);
    }

    /// <summary>
    ///     Works out how much room there is on the desktop for the inside of a window: the work area, less the window's title bar
    ///     and edges.
    /// </summary>
    /// <param name="windowHandle">SDL's handle for the window.</param>
    /// <returns>The room. It is the whole work area when the sizes of the title bar and edges cannot be read.</returns>
    public static Point GetRoomInsideWindow(IntPtr windowHandle)
    {
        var workArea = GetWorkArea();
        if (Sdl.GetWindowBordersSize(windowHandle, out var top, out var left, out var bottom, out var right) != Sdl.Success)
            return workArea;

        return new Point(workArea.X - left - right, workArea.Y - top - bottom);
    }

    /// <summary>Available desktop area (work area) as width/height in pixels. It leaves out the taskbar.</summary>
    /// <returns>The work area, or the whole monitor when it cannot be read.</returns>
    public static Point GetWorkArea()
    {
        if (Sdl.GetDisplayUsableBounds(Sdl.PrimaryDisplayIndex, out var sdlRect) != Sdl.Success)
            return GetDesktopResolution();

        return new Point(sdlRect.Width, sdlRect.Height);
    }
}
