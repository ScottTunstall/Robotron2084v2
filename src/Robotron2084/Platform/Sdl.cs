using System.Reflection;
using System.Runtime.InteropServices;
using Robotron2084.Platform.Models;

namespace Robotron2084.Platform;

/// <summary>The parts of SDL the game calls for itself. SDL is the library that talks to the desktop on each kind of computer.</summary>
/// <remarks>
///     MonoGame ships SDL with the game, and starts it when the game is made. These calls go to that same copy, so
///     they work alike on Windows and Linux.
/// </remarks>
internal static partial class Sdl
{
    /// <summary>SDL's number for the main monitor.</summary>
    public const int PrimaryDisplayIndex = 0;

    /// <summary>What SDL returns when a call has worked.</summary>
    public const int Success = 0;

    /// <summary>The flag that gives a message box its error icon.</summary>
    public const uint MessageBoxError = 0x00000010;

    /// <summary>The flag that gives a message box its warning icon.</summary>
    public const uint MessageBoxWarning = 0x00000020;

    /// <summary>The flag that puts a message box's buttons in order from the left.</summary>
    public const uint MessageBoxButtonsLeftToRight = 0x00000080;

    /// <summary>The flag for the message box button that the Return key presses.</summary>
    public const uint MessageBoxButtonReturnKey = 0x00000001;

    /// <summary>The flag for the message box button that the Escape key presses.</summary>
    public const uint MessageBoxButtonEscapeKey = 0x00000002;

    /// <summary>The library's name on Windows, without its extension.</summary>
    private const string LibraryName = "SDL2";

    /// <summary>The library's file name on Linux, which .NET cannot work out from <see cref="LibraryName" />.</summary>
    private const string LinuxLibraryFileName = "libSDL2-2.0.so.0";

    static Sdl()
    {
        NativeLibrary.SetDllImportResolver(typeof(Sdl).Assembly, GetLibraryHandle);
    }

    /// <summary>Gets how a monitor is set up on the desktop.</summary>
    /// <param name="displayIndex">SDL's number for the monitor.</param>
    /// <param name="sdlDisplayMode">The monitor's set-up.</param>
    /// <returns><see cref="Success" />, or a negative number when it could not be read.</returns>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetDesktopDisplayMode")]
    public static partial int GetDesktopDisplayMode(int displayIndex, out SdlDisplayMode sdlDisplayMode);

    /// <summary>Gets the part of a monitor that windows can use, which leaves out things like the taskbar.</summary>
    /// <param name="displayIndex">SDL's number for the monitor.</param>
    /// <param name="sdlRect">The usable part.</param>
    /// <returns><see cref="Success" />, or a negative number when it could not be read.</returns>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetDisplayUsableBounds")]
    public static partial int GetDisplayUsableBounds(int displayIndex, out SdlRect sdlRect);

    /// <summary>Gets how thick a window's title bar and edges are.</summary>
    /// <param name="windowHandle">SDL's handle for the window.</param>
    /// <param name="top">How tall the title bar is, in pixels.</param>
    /// <param name="left">How wide the left edge is, in pixels.</param>
    /// <param name="bottom">How tall the bottom edge is, in pixels.</param>
    /// <param name="right">How wide the right edge is, in pixels.</param>
    /// <returns><see cref="Success" />, or a negative number when they could not be read.</returns>
    [LibraryImport(LibraryName, EntryPoint = "SDL_GetWindowBordersSize")]
    public static partial int GetWindowBordersSize(IntPtr windowHandle, out int top, out int left, out int bottom, out int right);

    /// <summary>Shows a message with an OK button, and waits for it to be closed.</summary>
    /// <param name="flags">Which icon to show.</param>
    /// <param name="title">The words in the title bar.</param>
    /// <param name="message">The message.</param>
    /// <param name="parentWindow">The window it belongs to, or zero for none.</param>
    /// <returns><see cref="Success" />, or a negative number when it could not be shown.</returns>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowSimpleMessageBox", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int ShowSimpleMessageBox(
        uint flags,
        string title,
        string message,
        IntPtr parentWindow);

    /// <summary>Shows a message with buttons of its own, and waits for one to be pressed.</summary>
    /// <param name="sdlMessageBox">The message box.</param>
    /// <param name="buttonId">The number of the button that was pressed, or -1 when the box was closed without one.</param>
    /// <returns><see cref="Success" />, or a negative number when it could not be shown.</returns>
    [LibraryImport(LibraryName, EntryPoint = "SDL_ShowMessageBox")]
    public static partial int ShowMessageBox(in SdlMessageBox sdlMessageBox, out int buttonId);

    /// <summary>Finds the library under its Linux name.</summary>
    /// <param name="libraryName">The name of the library being loaded.</param>
    /// <param name="assembly">The code that is loading it.</param>
    /// <param name="dllImportSearchPath">Where to look for it.</param>
    /// <returns>The loaded library, or zero to let .NET find it in its usual way.</returns>
    private static IntPtr GetLibraryHandle(string libraryName, Assembly assembly, DllImportSearchPath? dllImportSearchPath)
    {
        if (libraryName == LibraryName && OperatingSystem.IsLinux())
            return NativeLibrary.Load(LinuxLibraryFileName, assembly, dllImportSearchPath);

        return IntPtr.Zero;
    }
}
