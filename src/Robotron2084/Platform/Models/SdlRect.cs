using System.Runtime.InteropServices;

namespace Robotron2084.Platform.Models;

/// <summary>A rectangle as SDL gives it: a corner and a size, in screen pixels.</summary>
/// <remarks>The fields are laid out as SDL's own <c>SDL_Rect</c>, so their order must not change.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlRect
{
    /// <summary>The left edge.</summary>
    public int X;

    /// <summary>The top edge.</summary>
    public int Y;

    /// <summary>How wide the rectangle is.</summary>
    public int Width;

    /// <summary>How tall the rectangle is.</summary>
    public int Height;
}
