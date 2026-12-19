using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.States.Attract;

namespace Robotron2084.States.Menus;

/// <summary>
///     The DEFINE INPUTS page's logic, with no MonoGame in it (notes §101) — the same
///     split the high score page uses (<see cref="HighScorePrintSequence" />): the state
///     draws and reads hardware, this decides what a keypress MEANS.
///     The page is ONE column of lines: player 1's eight stick lines, two blank lines, player
///     2's eight, two more blank lines, then the machine's single PAUSE line — twenty-one in
///     all, of which only <see cref="VisibleLines" /> are on screen at once. Two side-by-side
///     columns made the screen feel full, so player 2's section
///     sits BENEATH player 1's and the cursor SCROLLS between them.
///     Setting an input is deliberately TWO steps: <c>Enter</c> arms
///     the highlighted line, then the next thing pressed becomes the binding. Without it
///     the cursor keys could never be bound, since they are how the page is scrolled.
///     Scrolling is therefore only live while nothing is armed.
/// </summary>
public sealed class DefineInputsMenu
{
    /// <summary>Every line on the page, blank spacers included.</summary>
    public const int LineCount = PauseLine + 1;

    /// <summary>Lines per player: the four MOVE and four SHOOT directions of one stick pair.</summary>
    public const int LinesPerPlayer = 8;

    /// <summary>The PAUSE line's index — the last line, after both players and a gap.</summary>
    public const int PauseLine = PlayerTwoLine + LinesPerPlayer + SpacerLines;

    /// <summary>Player 2's first line — player 1's block, then the gap.</summary>
    public const int PlayerTwoLine = LinesPerPlayer + SpacerLines;

    /// <summary>
    ///     Blank lines between the sections, so player 1's block and player 2's do not
    ///     run together on screen: the cursor skips the gaps (and they make the
    ///     section boundary obvious when a scroll leaves both blocks visible).
    /// </summary>
    public const int SpacerLines = 2;

    /// <summary>
    ///     How many lines fit on screen at once. It is subtracted from <see cref="Line" />, with one added, to give
    ///     <see cref="FirstVisibleLine" /> when the cursor moves past the bottom of the page.
    /// </summary>
    public const int VisibleLines = LinesPerPlayer;

    /// <summary>The first line on screen, so the highlighted line is always in the window.</summary>
    public int FirstVisibleLine { get; private set; }

    /// <summary>True once Enter has armed the highlighted line for capture.</summary>
    public bool IsArmed { get; private set; }

    /// <summary>The highlighted line, from player 1's first MOVE to the PAUSE line.</summary>
    public int Line { get; private set; }

    /// <summary>The action a line sets, or null on a blank spacer or on the PAUSE line.</summary>
    public static InputAction? GetAction(int line)
    {
        return line switch
        {
            < LinesPerPlayer => InputActions.All[line],
            _ when line >= PlayerTwoLine && line < PlayerTwoLine + LinesPerPlayer =>
                InputActions.All[line - PlayerTwoLine],
            _ => null
        };
    }

    /// <summary>True for the blank lines that separate the sections (never highlightable).</summary>
    public static bool IsSpacer(int line)
    {
        return line != PauseLine && GetAction(line) is null;
    }

    /// <summary>
    ///     Which player owns an ACTION line: 0 for player 1, 1 for player 2. The PAUSE line and
    ///     the blank spacers have no owner — call <see cref="GetAction" /> first.
    /// </summary>
    public static int PlayerOf(int line)
    {
        return line < PlayerTwoLine ? 0 : 1;
    }

    /// <summary>Arms the highlighted line: the next input captured is assigned to it.</summary>
    public void Arm()
    {
        IsArmed = true;
    }

    /// <summary>
    ///     Gives the highlighted line its new binding and, in the two-step flow,
    ///     moves on to the next line and disarms. The PAUSE line has nowhere to go,
    ///     so the highlight stays there. Returns false when the page was not armed.
    /// </summary>
    public bool Assign(ControlSettings controlSettings, InputBinding binding)
    {
        if (!IsArmed || binding.Kind == InputBindingKind.None)
            return false;

        SetLine(controlSettings, Line, binding);
        if (Line < PauseLine)
            MoveTo(NextLine(Line));

        IsArmed = false;
        return true;
    }

    /// <summary>Disarms without assigning (Back while armed).</summary>
    public void CancelArm()
    {
        IsArmed = false;
    }

    /// <summary>Clears the highlighted line (Del) — both device slots go unbound.</summary>
    public void ClearHighlighted(ControlSettings controlSettings)
    {
        IsArmed = false;
        SetLine(controlSettings, Line, InputBinding.None);
    }

    /// <summary>The highlighted action, or null on the PAUSE line.</summary>
    public InputAction? GetHighlightedAction()
    {
        return GetAction(Line);
    }

    /// <summary>True when the highlight is on <paramref name="line" /> (and not mid-capture).</summary>
    public bool IsCursorOn(int line)
    {
        return !IsArmed && Line == line;
    }

    /// <summary>True while the highlight is on the shared PAUSE line.</summary>
    public bool IsPauseLine()
    {
        return Line == PauseLine;
    }

    /// <summary>Scrolls the highlight down one line, wrapping and skipping the spacers.</summary>
    public void MoveDown()
    {
        if (!IsArmed)
            MoveTo(NextLine(Line));
    }

    /// <summary>
    ///     Scrolls the highlight up one line, wrapping round the whole page and stepping over
    ///     the blank spacers, and brings it into the window.
    /// </summary>
    public void MoveUp()
    {
        if (!IsArmed)
            MoveTo(GetPreviousLine(Line));
    }

    /// <summary>The page's <c>R</c>: every line of both players, and PAUSE, back to the factory scheme.</summary>
    public void ResetAll(ControlSettings controlSettings)
    {
        controlSettings.ResetToDefaults();
    }

    /// <summary>The nearest line above that is not a blank spacer, wrapping round the page.</summary>
    private static int GetPreviousLine(int line)
    {
        var candidate = line;
        do
        {
            var isOnFirstLine = candidate == 0;
            if (isOnFirstLine)
                candidate = PauseLine;
            else
                candidate--;
        } while (IsSpacer(candidate) && candidate != line);

        return candidate;
    }

    /// <summary>The nearest line below that is not a blank spacer, wrapping round the page.</summary>
    private static int NextLine(int line)
    {
        var candidate = line;
        do
        {
            var isOnLastLine = candidate == PauseLine;
            if (isOnLastLine)
                candidate = 0;
            else
                candidate++;
        } while (IsSpacer(candidate) && candidate != line);

        return candidate;
    }

    /// <summary>Writes one line — the device slot the new binding belongs to, or both for a clear.</summary>
    private static void SetLine(ControlSettings controlSettings, int line, InputBinding binding)
    {
        var isClearing = binding.Kind == InputBindingKind.None;
        if (line == PauseLine)
        {
            SetPauseLine(controlSettings, binding, isClearing);
            return;
        }

        var controls = controlSettings[PlayerOf(line)];
        var action = GetAction(line)!.Value;
        if (isClearing)
        {
            controls[action] = ActionBinding.None;
            return;
        }

        controls[action] = controls[action].With(binding);
    }

    /// <summary>Writes the pause line: the new binding, or none for a clear.</summary>
    private static void SetPauseLine(ControlSettings controlSettings, InputBinding binding, bool isClearing)
    {
        if (isClearing)
        {
            controlSettings.Pause = InputBinding.None;
            return;
        }

        controlSettings.Pause = binding;
    }

    /// <summary>Moves the highlight and scrolls the window just enough to keep it visible.</summary>
    private void MoveTo(int line)
    {
        Line = line;
        if (Line < FirstVisibleLine)
            FirstVisibleLine = Line;
        else if (Line >= FirstVisibleLine + VisibleLines)
            FirstVisibleLine = Line - VisibleLines + 1;
    }
}
