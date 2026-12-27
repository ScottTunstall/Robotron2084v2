using System.Runtime.InteropServices;

namespace Robotron2084.Platform.Models;

/// <summary>A button on a message box, as SDL takes it.</summary>
/// <remarks>The fields are laid out as SDL's own <c>SDL_MessageBoxButtonData</c>, so their order must not change.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlMessageBoxButton
{
    /// <summary>Which keys press the button.</summary>
    public uint Flags;

    /// <summary>The number SDL gives back when the button is pressed.</summary>
    public int ButtonId;

    /// <summary>The words on the button, in UTF-8.</summary>
    public IntPtr Text;
}
