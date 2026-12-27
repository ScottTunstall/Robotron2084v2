using System.Runtime.InteropServices;
using System.Windows.Input;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Holds a key down for the thread of the test alone. The real keyboard, and every other program, is left alone.</summary>
public static class KeyboardOfThread
{
    private const int KeyCount = 256;

    private const byte HeldDown = 0x80;

    /// <summary>The key the test is holding down, or none.</summary>
    [ThreadStatic]
    private static Key _heldKey;

    /// <summary>Does something while a key is held down.</summary>
    /// <param name="key">The key.</param>
    /// <param name="action">What to do.</param>
    public static void Hold(Key key, Action action)
    {
        _heldKey = key;
        Apply();
        try
        {
            action();
        }
        finally
        {
            _heldKey = Key.None;
            Apply();
        }
    }

    /// <summary>Makes the key the test is holding the only one that is down, or none. It goes before every key press and click that a test makes up.</summary>
    /// <remarks>Windows can bring the real keyboard back at any time, and somebody may be typing on it while the tests run.</remarks>
    public static void Apply()
    {
        var keyStates = new byte[KeyCount];
        if (_heldKey != Key.None)
            keyStates[KeyInterop.VirtualKeyFromKey(_heldKey)] = HeldDown;

        SetKeyboardState(keyStates);
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] keyStates);
}
