using Microsoft.Xna.Framework;

namespace Robotron2084.States.Attract;

/// <summary>
///     The arcade high score table's geometry (notes §98.3), read out of RRTABLE's
///     <c>TABLE</c>/<c>PRJNK</c> calls. Cursors are the ROM's own (column, row)
///     units — a column is two pixels — and every number here is a ROM constant:
///     <list type="bullet">
///         <item>
///             TODAY'S list: LARGE font at <c>LDX #$1A35</c> = column 26, row 53,
///             <c>$502</c> = 5 per column × 2 columns, <c>$934</c> = 9 rows / 52 columns apart;
///         </item>
///         <item>
///             ALL-TIME list: SMALL font at <c>LDX #$1488</c> = column 20, row 136,
///             <c>$C03</c> = 12 per column × 3 columns, <c>$728</c> = 7 rows / 40 columns apart;
///         </item>
///         <item>the headers (<c>SCRMEP</c>) at column 53, rows 37 and 110;</item>
///         <item>the operator's top entry at <c>LDX #$157A</c> = column 21, row 122.</item>
///     </list>
///     A row is printed as " N) " (message 111 <c>INDMEP</c>), then the three
///     initials, then the score at a FIXED offset from the post-rank cursor —
///     11 columns in the large font, 12 in the small one (RRTABLE's
///     <c>LDA PD,U / LDB #3 / MUL / LSRB / INCB</c>, in column units).
/// </summary>
public static class HighScoreTableLayout
{
    public const int AllTimeHeaderRow = 110;

    public const int AllTimeRow = 136;

    public const int AllTimeRows = AllTimePerColumn * AllTimeColumns;

    public const int AllTimeScoreOffsetColumns = 12;

    public const int FrameEraseLastStroke = 48;

    public const int FrameEraseStrokeCount = FrameEraseLastStroke + 1;

    public const int FrameFirstStroke = 0;

    public const int FrameLastStroke = 56;

    // (col 6, row 13)
    // (col 14, row 29)
    public const int FrameStrokeCount = FrameLastStroke + 1;

    public const int FrameStrokesPerArcadeFrame = 2;

    public const int HeaderColumn = 53;

    // Above this many entries the ROM's extra "5 ENTRIES MAXIMUM" rule applies
    // (notes §98.4); the display itself only ever shows the first N.
    /// <summary>
    ///     The row the page's title is printed at, when it has one: in the strip above the frame, whose outside edge is at
    ///     row 13 once its last stroke is drawn. Port only.
    /// </summary>
    public const int TitleRow = 4;

    public const int TodayHeaderRow = 37;
    public const int TodayRow = 53;

    /// <summary>Rows the screen has room for (the ROM prints exactly these many).</summary>
    public const int TodayRows = TodayPerColumn * TodayColumns;

    public const int TodayScoreOffsetColumns = 11;
    public const int TopColumn = 21;
    public const int TopRow = 122;

    private const int AllTimeColumn = 20;

    private const int AllTimeColumns = 3;

    private const int AllTimeColumnStep = 40;

    private const int AllTimePerColumn = 12;

    private const int AllTimeRowStep = 7;

    private const int FrameHalfWidthColumns = 27;

    // ---- the frame (`FRAMER` → `MARQ`, notes §98.5) -------------------------------
    // FRAMER hands MARQ two inclusive corners and walks them apart, two strokes a ROM
    // frame: stroke 0 is (col 62, row 125)-(col 89, row 127), and every step takes the
    // upper-left up-left by one column and two rows while the lower-right goes the same
    // way out, so a stroke is always 28 columns wide and 3 rows tall. Pass 1 stops when
    // the upper-left reaches the terminal point `$060D` = (col 6, row 13); the erase pass
    // restarts at stroke 0 with flavour 0 (black) and stops at `$0E1D` = (col 14, row 29).
    // What is left visible is the band between those two — 8 columns and 16 rows thick.
    private const int FrameStartColumn = 62;

    private const int FrameStartRow = 125;

    private const int TodayColumn = 26;

    private const int TodayColumns = 2;
    private const int TodayColumnStep = 52;
    private const int TodayPerColumn = 5;
    private const int TodayRowStep = 9;

    /// <summary>
    ///     The (column, row) of the ROM's cursor for all-time rank <paramref name="index" /> (1-based; rank 1 is the top
    ///     entry).
    /// </summary>
    public static (int Column, int Row) GetAllTimePosition(int index)
    {
        var zeroBasedIndex = index - 2; // the list starts at rank 2 (rank 1 is the top entry)
        return (
            AllTimeColumn + (zeroBasedIndex / AllTimePerColumn * AllTimeColumnStep),
            AllTimeRow + (zeroBasedIndex % AllTimePerColumn * AllTimeRowStep));
    }

    /// <summary>
    ///     The hatched band the frame leaves once it is finished — the strokes after the erase pass, from
    ///     <see cref="FrameEraseLastStroke" /> + 1 out to <see cref="FrameLastStroke" /> — as four rectangles in arcade pixels:
    ///     its top, its bottom, its left side and its right side. Every pixel any of those strokes can light is inside one of
    ///     them, and nothing inside the band is. Port only: what moves behind the page keeps out of them.
    /// </summary>
    public static IReadOnlyList<Rectangle> GetFrameBandAreas()
    {
        var (outerLeft, outerTop, outerRight, outerBottom) = GetFrameStroke(FrameLastStroke);
        var insideLeft = GetFrameInsideLeftColumn();
        var insideRight = GetFrameInsideRightColumn();
        var insideTop = GetFrameInsideTopRow();
        var insideBottom = GetFrameInsideBottomRow();

        // A stroke's top and bottom rows run right out to its rectangle's right column, though its right edge is the two
        // columns just inside that (see DrawStroke), so the band reaches the outermost rectangle's right column.
        var bandWidth = outerRight - outerLeft + 1;
        var sideHeight = insideBottom - insideTop + 1;
        return
        [
            new Rectangle(outerLeft, outerTop, bandWidth, insideTop - outerTop),
            new Rectangle(outerLeft, insideBottom + 1, bandWidth, outerBottom - insideBottom),
            new Rectangle(outerLeft, insideTop, insideLeft - outerLeft, sideHeight),
            new Rectangle(insideRight + 1, insideTop, outerRight - insideRight, sideHeight)
        ];
    }

    /// <summary>
    ///     The lowest row inside the finished frame: one pixel above its bottom edge, whose innermost stroke lights the two
    ///     rows below this one. Port only.
    /// </summary>
    public static int GetFrameInsideBottomRow()
    {
        return GetFrameStroke(FrameEraseLastStroke + 1).Bottom - 2;
    }

    /// <summary>
    ///     Stroke <paramref name="stroke" />'s rectangle in ARCADE PIXELS, inclusive: MARQ's
    ///     corners are (column, row) units and one column is two pixels.
    /// </summary>
    public static (int Left, int Top, int Right, int Bottom) GetFrameStroke(int stroke)
    {
        return (
            2 * (FrameStartColumn - stroke),
            FrameStartRow - (2 * stroke),
            (2 * (FrameStartColumn + FrameHalfWidthColumns + stroke)) + 1,
            FrameStartRow + 2 + (2 * stroke)
        );
    }

    /// <summary>
    ///     The palette index stroke <paramref name="stroke" /> is drawn in. MARQ's flavour is a
    ///     packed byte whose nibbles are the outer and inner pixel's palette index, and FRAMER walks it
    ///     DOWN a stroke at a time: `GETA`'s <c>SUBA #$11</c> subtracts IN PLACE (the `$88` is
    ///     only reloaded once that subtraction reaches zero), so the growing pass lays down
    ///     <c>$11, $88, $77, $66, $55, $44, $33, $22, $11 …</c> — A SLOT PER STROKE, eight of
    ///     them repeating. That is why <c>LOOPP</c> shifts a register of exactly EIGHT palette indices, and
    ///     why the arcade's wall reads as several colours at once: the eight visible strokes are palette indices
    ///     eight to one, each showing a COLTAB colour three frames apart in the walk.
    /// </summary>
    public static int GetFrameStrokePaletteIndex(int stroke)
    {
        if (stroke <= 0)
            return 1;

        return 8 - ((stroke - 1) % 8);
    }

    /// <summary>
    ///     MARQ's hatch: of every pair of pixels its two horizontal passes and its two
    ///     vertical passes light exactly ONE — the outer pixel taking the flavour's high
    ///     nibble, the inner one the low.
    /// </summary>
    public static bool IsFramePixelLit(int arcadeX, int arcadeY)
    {
        return ((arcadeX + arcadeY) & 1) != 0;
    }

    /// <summary>The (column, row) of the ROM's cursor for today's rank <paramref name="index" /> (1-based).</summary>
    public static (int Column, int Row) GetTodayPosition(int index)
    {
        var zeroBasedIndex = index - 1;
        return (
            TodayColumn + (zeroBasedIndex / TodayPerColumn * TodayColumnStep),
            TodayRow + (zeroBasedIndex % TodayPerColumn * TodayRowStep));
    }

    /// <summary>The leftmost column inside the finished frame, just right of its innermost stroke's two-pixel left edge.</summary>
    private static int GetFrameInsideLeftColumn()
    {
        return GetFrameStroke(FrameEraseLastStroke + 1).Left + 2;
    }

    /// <summary>
    ///     The rightmost column inside the finished frame, just left of its innermost stroke's right edge, which lights the
    ///     columns two and one inside its rectangle's right column.
    /// </summary>
    private static int GetFrameInsideRightColumn()
    {
        return GetFrameStroke(FrameEraseLastStroke + 1).Right - 3;
    }

    /// <summary>The top row inside the finished frame, just below its innermost stroke's two-row top edge.</summary>
    private static int GetFrameInsideTopRow()
    {
        return GetFrameStroke(FrameEraseLastStroke + 1).Top + 2;
    }
}
