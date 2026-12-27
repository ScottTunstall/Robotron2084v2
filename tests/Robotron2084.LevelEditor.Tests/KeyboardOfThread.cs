using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Holds a key down for the thread of the test alone. The real keyboard, and every other program, is left alone.</summary>
public static class KeyboardOfThread
{
    private const int KeyCount = 256;

    private const byte HeldDown = 0x80;

    /// <summary>Does something while a key is held down.</summary>
    /// <param name="key">The key.</param>
    /// <param name="action">What to do.</param>
    public static void Hold(Key key, Action action)
    {
        var before = new byte[KeyCount];
        GetKeyboardState(before);

        var held = before.ToArray();
        held[KeyInterop.VirtualKeyFromKey(key)] = HeldDown;
        SetKeyboardState(held);
        try
        {
            action();
        }
        finally
        {
            SetKeyboardState(before);
        }
    }

    /// <summary>Lets go of every key, so that one held down on the real keyboard while a test runs makes no difference.</summary>
    public static void ReleaseAll()
    {
        SetKeyboardState(new byte[KeyCount]);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetKeyboardState([Out] byte[] keyStates);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] keyStates);
}
