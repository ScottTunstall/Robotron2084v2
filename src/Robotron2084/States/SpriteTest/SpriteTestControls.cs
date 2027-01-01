using Microsoft.Xna.Framework.Input;
using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Input;
using Robotron2084.Input.Models;

namespace Robotron2084.States.SpriteTest;

/// <summary>The controls of the SPRITE TEST page (<see cref="SpriteTestState" />). Port only.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Choose a sprite: Up and Down, or a controller's shoulder buttons. Enter and Backspace do the same as Down
///             and
///             Up. Page Down and Page Up, or a controller's triggers, move <see cref="PageStep" /> at a time.
///         </item>
///         <item>Steer the sprite: hold Ctrl with the arrow keys, or use a controller's pad or its left stick.</item>
///         <item>Close the page: a controller's B button. F10 and Escape close it too, but the game itself sees to that.</item>
///     </list>
/// </remarks>
public static class SpriteTestControls
{
    /// <summary>How many sprites Page Up and Page Down, and a controller's triggers, move.</summary>
    public const int PageStep = 5;

    /// <summary>How far a controller's trigger must be pulled before it counts as touched, from 0 to 1.</summary>
    private const float TriggerTouchedAt = 0.25f;

    /// <summary>Gets how far to move through the list: 0 to stay, more than 0 for further on, less than 0 for back.</summary>
    /// <param name="presses">What went down this tick.</param>
    public static int GetStep(InputPresses presses)
    {
        if (presses.WasPressed(Keys.Enter, Buttons.RightShoulder) || WasArrowPressed(presses, Keys.Down))
            return 1;

        if (WasPreviousPressed(presses))
            return -1;

        if (presses.WasPressed(Keys.PageDown, Buttons.RightTrigger))
            return PageStep;

        return presses.WasPressed(Keys.PageUp, Buttons.LeftTrigger) ? -PageStep : 0;
    }

    /// <summary>Says whether any key is down, or any button, pad, stick or trigger on either controller is in use.</summary>
    /// <param name="now">This tick's input.</param>
    public static bool IsAnyControlTouched(InputSnapshot now)
    {
        return now.KeyboardState.GetPressedKeyCount() > 0 || IsPadTouched(now.PlayerOneGamePadState) || IsPadTouched(now.PlayerTwoGamePadState);
    }

    /// <summary>
    ///     Reads the way held on the arrow keys while Ctrl is held, on either controller's pad, or on either controller's left
    ///     stick.
    /// </summary>
    /// <param name="now">This tick's input.</param>
    /// <returns>The way held, or null when none is, or when opposite ways cancel out.</returns>
    public static Direction8? ReadHeldDirection(InputSnapshot now)
    {
        var x = 0;
        var y = 0;
        if (IsControlHeld(now))
            AddHeld(now.KeyboardState.IsKeyDown(Keys.Left), now.KeyboardState.IsKeyDown(Keys.Right),
                now.KeyboardState.IsKeyDown(Keys.Up), now.KeyboardState.IsKeyDown(Keys.Down), ref x, ref y);

        foreach (var pad in new[] { now.PlayerOneGamePadState, now.PlayerTwoGamePadState })
        {
            AddHeld(pad.IsButtonDown(Buttons.DPadLeft), pad.IsButtonDown(Buttons.DPadRight),
                pad.IsButtonDown(Buttons.DPadUp),
                pad.IsButtonDown(Buttons.DPadDown), ref x, ref y);
            var stick = GamePadSticks.Read(pad, false);
            AddHeld(stick.X < 0, stick.X > 0, stick.Y < 0, stick.Y > 0, ref x, ref y);
        }

        return Direction8Extensions.CreateFromDelta(new IntVector2(Math.Sign(x), Math.Sign(y)));
    }

    /// <summary>Says whether the page was closed from a controller.</summary>
    /// <param name="presses">What went down this tick.</param>
    public static bool WasClosePressed(InputPresses presses)
    {
        return presses.WasButtonPressed(Buttons.B);
    }

    private static bool WasPreviousPressed(InputPresses presses)
    {
        return presses.WasPressed(Keys.Back, Buttons.LeftShoulder) || WasArrowPressed(presses, Keys.Up);
    }

    /// <summary>Says whether an arrow key went down to move through the list. With Ctrl held, the arrow keys steer the sprite instead.</summary>
    /// <param name="presses">What went down this tick.</param>
    /// <param name="arrowKey">The arrow key.</param>
    private static bool WasArrowPressed(InputPresses presses, Keys arrowKey)
    {
        return !IsControlHeld(presses.Now) && presses.WasKeyPressed(arrowKey);
    }

    /// <summary>Says whether anything on a controller is pressed, pushed or pulled.</summary>
    /// <param name="pad">The controller.</param>
    private static bool IsPadTouched(GamePadState pad)
    {
        if (!pad.IsConnected)
            return false;

        var isButtonDown = pad.Buttons != new GamePadButtons() || pad.DPad != new GamePadDPad();
        var isStickPushed = GamePadSticks.Read(pad, false) != IntVector2.Zero ||
                            GamePadSticks.Read(pad, true) != IntVector2.Zero;
        var isTriggerPulled = pad.Triggers.Left > TriggerTouchedAt || pad.Triggers.Right > TriggerTouchedAt;
        return isButtonDown || isStickPushed || isTriggerPulled;
    }

    /// <summary>Adds what one control is holding to the sideways and up-and-down totals.</summary>
    private static void AddHeld(bool isLeft, bool isRight, bool isUp, bool isDown, ref int x, ref int y)
    {
        if (isLeft)
            x--;
        if (isRight)
            x++;
        if (isUp)
            y--;
        if (isDown)
            y++;
    }

    /// <summary>Says whether either Ctrl key is down.</summary>
    private static bool IsControlHeld(InputSnapshot now)
    {
        return now.KeyboardState.IsKeyDown(Keys.LeftControl) || now.KeyboardState.IsKeyDown(Keys.RightControl);
    }
}
