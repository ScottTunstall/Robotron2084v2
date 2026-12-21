using System.Runtime.InteropServices;

namespace Robotron2084.Platform.Models;

/// <summary>How a monitor is set up, as SDL gives it: its size in pixels and how often it redraws.</summary>
/// <remarks>The fields are laid out as SDL's own <c>SDL_DisplayMode</c>, so their order must not change.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlDisplayMode
{
    /// <summary>SDL's number for the way a pixel's colour is stored.</summary>
    public uint PixelFormat;

    /// <summary>How many pixels wide the monitor is.</summary>
    public int Width;

    /// <summary>How many pixels tall the monitor is.</summary>
    public int Height;

    /// <summary>How many times a second the monitor redraws.</summary>
    public int RefreshRate;

    /// <summary>SDL's own data.</summary>
    public IntPtr DriverData;
}
