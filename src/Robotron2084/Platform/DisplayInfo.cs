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

    /// <summary>Available desktop area (work area) as width/height in pixels. It leaves out the taskbar.</summary>
    /// <returns>The work area, or the whole monitor when it cannot be read.</returns>
    public static Point GetWorkArea()
    {
        if (Sdl.GetDisplayUsableBounds(Sdl.PrimaryDisplayIndex, out var sdlRect) != Sdl.Success)
            return GetDesktopResolution();

        return new Point(sdlRect.Width, sdlRect.Height);
    }
}
