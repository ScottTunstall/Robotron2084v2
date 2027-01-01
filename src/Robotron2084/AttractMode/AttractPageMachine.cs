using Robotron2084.AttractMode.Models;
using Robotron2084.Core;

namespace Robotron2084.AttractMode;

/// <summary>
///     Reads the attract movie's page script, which says what to print and when to start each little program, and
///     keeps the text that is on the screen.
/// </summary>
/// <remarks>
///     It reads a stream of bytes that is part text, part actions and part sleeps:
///     <list type="bullet">
///         <item>
///             a byte below 10 is an action — CURSAB, CLEARM, NEWLIN, SCRPT, SNOOZE,
///             MESS, DONE, COLOR, GRUNTS, DONE2;
///         </item>
///         <item>
///             10 is the port's own action: wait until a part of the movie is done, however long it takes
///             (<see cref="PageScriptOpcodes.WaitUntilDone" />);
///         </item>
///         <item>a byte of $5F or more is a sleep that many fiftieths of a second;</item>
///         <item>
///             anything else is a character to blit in the LARGE font — one every
///             three frames, exactly the ROM's `NAP 3`.
///         </item>
///     </list>
///     <para>Besides reading the bytes:</para>
///     <list type="bullet">
///         <item>
///             It starts the object machine's programs (SCRPT, FORK, GRUNTS) and builds the layer of text that is
///             drawn.
///         </item>
///         <item>It runs one <see cref="StepFrame" /> for each 50th of a second.</item>
///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>SPWAKE</c> (notes §95.2)</item>
///         <item>Disassembly: the unlabelled loop at $79DD, started from $79D4</item>
///     </list>
/// </remarks>
public sealed class AttractPageMachine
{
    /// <summary>The row where clearing the text starts: row 48.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>CLRMP</c>, which clears from <c>TOPLEF</c> plus $10</item>
    ///         <item>Disassembly: <c>CLEAR_AREA_READY_FOR_TEXT_PRINTING</c> ($7A9C)</item>
    ///     </list>
    /// </remarks>
    private const int ClearTopRow = 48;

    /// <summary>How wide the cleared block of text is, in arcade pixels.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>CLRMP</c>, which clears $74 columns</item>
    ///         <item>Disassembly: <c>CLEAR_AREA_READY_FOR_TEXT_PRINTING</c> ($7A9C)</item>
    ///     </list>
    /// </remarks>
    private const int ClearWidth = 232;

    /// <summary>How tall the score row's message is, in rows.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>MESSP</c>, which clears a block $74 wide and 6 tall</item>
    ///         <item>Disassembly: <c>PRINT_CHARACTER_NAME_FROM_SCRIPT</c> ($7A60)</item>
    ///     </list>
    /// </remarks>
    private const int MessageHeight = 6;

    /// <summary>The row of the score row, where the name popups are shown: row 216.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>MESHIT</c>, row $D8</item>
    ///         <item>Disassembly: <c>PRINT_CHARACTER_NAME_FROM_SCRIPT</c> ($7A60)</item>
    ///     </list>
    /// </remarks>
    private const int MessageRow = 216;

    /// <summary>How far in from the left edge the text starts, in arcade pixels.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>LEFT</c>, $14 columns</item>
    ///         <item>Disassembly: <c>SET_X_COORD_TO_20_AND_ADD_11_PIXELS_TO_Y_COORD</c> ($7AB6)</item>
    ///     </list>
    /// </remarks>
    private const int TextLeft = 40;

    /// <summary>How many bytes <see cref="PageScriptOpcodes.WaitUntilDone" /> takes with its operand.</summary>
    private const int WaitUntilDoneLength = 2;

    /// <summary>The start of each of the four programs a grunt can follow.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRSCRIPT.ASM</c> <c>GSTRTS</c></item>
    ///         <item>Disassembly: <c>CREATE_14_GRUNTS_FOR_DEMO</c> ($7A29)</item>
    ///     </list>
    /// </remarks>
    private static readonly int[] GruntScripts = [0x84F5, 0x8517, 0x8540, 0x8567];

    private readonly AttractObjectMachine _attractObjectMachine;
    private readonly AttractMovieData _movieData;
    private readonly Random _random;
    private readonly byte[] _scriptBytes;
    private readonly List<MovieTextCell> _textCells = [];
    private int _cursorX = TextLeft;
    private int _cursorY;
    private int _gruntsLeft;
    private int _gruntTimer;
    private int _scriptIndex;
    private int _waitArcadeFrames;

    /// <summary>Makes the machine that runs the page script.</summary>
    /// <param name="movieData">The ROM's movie data: the messages and the font widths the pages print with.</param>
    /// <param name="scriptBytes">The page script.</param>
    /// <param name="attractObjectMachine">The machine that runs the object scripts the page starts.</param>
    /// <param name="random">Where the machine's random numbers come from.</param>
    public AttractPageMachine(AttractMovieData movieData, byte[] scriptBytes, AttractObjectMachine attractObjectMachine, Random random)
    {
        _movieData = movieData;
        _scriptBytes = scriptBytes;
        _attractObjectMachine = attractObjectMachine;
        _random = random;
    }

    /// <summary>The script reached DONE / DONE2.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>The name popup currently in the score row, if any.</summary>
    public MovieMessage? Message { get; private set; }

    /// <summary>How many pages of the story have started. Each page starts by clearing the text of the page before it.</summary>
    public int PagesStarted { get; private set; }

    /// <summary>Every character currently on the story screen.</summary>
    public IReadOnlyList<MovieTextCell> TextCells => _textCells;

    /// <summary>The palette index the text is printed in now.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>TEXCOL</c></item>
    ///         <item>Disassembly: <c>SET_TEXT_COLOUR_FROM_SCRIPT</c> ($7A5A)</item>
    ///     </list>
    /// </remarks>
    private int TextPaletteIndex { get; set; } = 10;

    /// <summary>Runs one fiftieth of a second of the page script.</summary>
    public void StepFrame()
    {
        SpawnQueuedGrunts();

        if (_waitArcadeFrames > 0 && --_waitArcadeFrames > 0)
            return;

        while (!IsFinished && _waitArcadeFrames <= 0)
            RunNextOpcode();
    }

    /// <summary>Turns one of the arcade font's codes into the character it draws.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>The codes are in the order of the arcade's font table.</item>
    ///         <item>Original source: <c>RRF.ASM</c> <c>PR57V</c>, which prints a character</item>
    ///         <item>Disassembly: <c>BLIT_LARGE_CHARACTER</c> ($6023)</item>
    ///     </list>
    /// </remarks>
    private static char? DecodeCharacter(byte code)
    {
        return code switch
        {
            0x3A => ' ',
            0x3B => '!',
            0x3C => ',',
            0x3D => '.',
            0x3F => ':',
            0x40 => '-',
            0x5B => '(',
            0x5C => ')',
            >= 0x30 and <= 0x39 => (char)code,
            >= 0x41 and <= 0x5A => (char)code,
            _ => null
        };
    }

    /// <summary>Takes away every character inside a block that is cleared.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRF.ASM</c> <c>BLKCLR</c></item>
    ///         <item>Disassembly: no address in the disassembly (a name of the original source only)</item>
    ///     </list>
    /// </remarks>
    private void ClearTextCells(int x, int y, int width, int height)
    {
        _textCells.RemoveAll(cell =>
            cell.X >= x && cell.X < x + width &&
            cell.Y >= y && cell.Y < y + height);

        if (Message is { } message &&
            message.X >= x && message.X < x + width &&
            message.Y >= y && message.Y < y + height)
            Message = null;
    }

    private string GetMessageText(int number)
    {
        var index = number - _movieData.FirstMessageNumber;
        var isKnownMessage = index >= 0 && index < _movieData.Messages.Length;
        if (!isKnownMessage)
            return string.Empty;

        return _movieData.Messages[index];
    }

    private byte NextByte()
    {
        return _scriptBytes[_scriptIndex++];
    }

    private int NextWord()
    {
        return (NextByte() << 8) | NextByte();
    }

    /// <summary>
    ///     Runs the script's next byte: an action, a wait, or a character to print, which is followed by a wait of 3 arcade frames.
    ///     The end of the script finishes the page.
    /// </summary>
    private void RunNextOpcode()
    {
        if (_scriptIndex >= _scriptBytes.Length)
        {
            IsFinished = true;
            return;
        }

        var opcode = _scriptBytes[_scriptIndex++];
        if (opcode <= PageScriptOpcodes.WaitUntilDone)
        {
            RunAction(opcode);
            return;
        }

        if (opcode >= 0x5F)
        {
            _waitArcadeFrames = opcode;
            return;
        }

        PrintCharacter(opcode);
        _waitArcadeFrames = 3;
    }

    /// <summary>Prints one character at the pen, and moves the pen along.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>The pen moves along by the character's width plus 1 pixel.</item>
    ///         <item>A code outside $30 to $5E draws nothing and does not move the pen.</item>
    ///         <item>A space arrives as $20, and is swapped for the table's blank character, $3A, first.</item>
    ///         <item>Original source: <c>RRF.ASM</c> <c>PR57V</c>, which prints a character</item>
    ///         <item>Disassembly: <c>BLIT_LARGE_CHARACTER</c> ($6023)</item>
    ///     </list>
    /// </remarks>
    private void PrintCharacter(byte code)
    {
        if (code == 0x20)
            code = 0x3A;

        if (code < 0x30 || code > 0x5E)
            return;

        if (DecodeCharacter(code) is { } character)
            SetCharacterAtCursor(character);

        _cursorX += _movieData.FontWidths[code - 0x30] + 1;
    }

    /// <summary>Puts a character at the cursor, in place of the last one printed if that is where it stands.</summary>
    /// <param name="character">The character.</param>
    private void SetCharacterAtCursor(char character)
    {
        if (_textCells.Count > 0 && _textCells[^1].X == _cursorX && _textCells[^1].Y == _cursorY)
            _textCells.RemoveAt(_textCells.Count - 1);

        _textCells.Add(new MovieTextCell(_cursorX, _cursorY, character, TextPaletteIndex));
    }

    /// <summary>Runs a page-script action: the flow opcodes here, the text opcodes in <see cref="RunTextAction" />.</summary>
    private void RunAction(byte opcode)
    {
        switch (opcode)
        {
            case PageScriptOpcodes.StartScript:
                _attractObjectMachine.StartScript(NextWord());
                return;

            case PageScriptOpcodes.Pause:
                _waitArcadeFrames = NextByte();
                return;

            case PageScriptOpcodes.Done:
            case PageScriptOpcodes.Done2:
                IsFinished = true;
                return;

            case PageScriptOpcodes.Grunts: // 14 of them, one every 16 frames (the ROM's GRPROC).
                _gruntsLeft = 14;
                _gruntTimer = 16;
                return;

            case PageScriptOpcodes.WaitUntilDone:
                WaitUntilDone();
                return;

            default:
                RunTextAction(opcode);
                return;
        }
    }

    /// <summary>Runs a page-script text action: the cursor, the clear, the name popup and the colour.</summary>
    private void RunTextAction(byte opcode)
    {
        switch (opcode)
        {
            case PageScriptOpcodes.Cursor:
                _cursorX = NextByte() * ScreenSize.ArcadePixelsPerByte;
                _cursorY = NextByte();
                return;

            case PageScriptOpcodes.Clear:
                {
                    PagesStarted++;
                    int row = NextByte();
                    int range = NextByte();
                    _cursorX = TextLeft;
                    _cursorY = row;
                    ClearTextCells(TextLeft, ClearTopRow, ClearWidth, range - 0x10);
                    return;
                }

            case PageScriptOpcodes.NewLine:
                _cursorX = TextLeft;
                _cursorY += 11;
                return;

            case PageScriptOpcodes.Message: // a name popup
                {
                    var x = NextByte() * ScreenSize.ArcadePixelsPerByte;
                    int number = NextByte();
                    ClearTextCells(TextLeft, MessageRow, ClearWidth, MessageHeight);
                    Message = new MovieMessage(
                        x,
                        MessageRow,
                        GetMessageText(number),
                        TextPaletteIndex);
                    return;
                }

            case PageScriptOpcodes.Colour:
                TextPaletteIndex = NextByte() >> 4;
                return;
        }
    }

    private void SpawnQueuedGrunts()
    {
        if (_gruntsLeft <= 0)
            return;

        if (--_gruntTimer > 0)
            return;

        _gruntTimer = 16;
        _gruntsLeft--;
        _attractObjectMachine.StartScript(GruntScripts[_random.Next(GruntScripts.Length)]);
    }

    /// <summary>Holds the script back until the part of the movie named by the action's operand is done.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Until then the action is read again in the next 50th of a second.</item>
    ///         <item>Port only: the arcade's page script has no such action (notes §147).</item>
    ///     </list>
    /// </remarks>
    private void WaitUntilDone()
    {
        if (AttractSequenceDoneRules.IsDone((AttractSequence)NextByte(), _attractObjectMachine))
            return;

        _scriptIndex -= WaitUntilDoneLength;
        _waitArcadeFrames = 1;
    }
}
