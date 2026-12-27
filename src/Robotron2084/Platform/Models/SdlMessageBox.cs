using System.Runtime.InteropServices;

namespace Robotron2084.Platform.Models;

/// <summary>A message box with buttons of its own, as SDL takes it.</summary>
/// <remarks>The fields are laid out as SDL's own <c>SDL_MessageBoxData</c>, so their order must not change.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct SdlMessageBox
{
    /// <summary>Which icon to show, and which way the buttons go.</summary>
    public uint Flags;

    /// <summary>The window it belongs to, or zero for none.</summary>
    public IntPtr ParentWindow;

    /// <summary>The words in the title bar, in UTF-8.</summary>
    public IntPtr Title;

    /// <summary>The message, in UTF-8.</summary>
    public IntPtr Message;

    /// <summary>How many buttons there are.</summary>
    public int ButtonCount;

    /// <summary>The first of the buttons, which are <see cref="SdlMessageBoxButton" />s one after another.</summary>
    public IntPtr Buttons;

    /// <summary>The colours, or zero for the desktop's own.</summary>
    public IntPtr ColourScheme;
}
