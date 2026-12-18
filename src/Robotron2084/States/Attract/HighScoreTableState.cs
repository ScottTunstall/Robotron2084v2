using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Hud;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Palette;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Robotron2084.States.Attract.Models;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.Attract;

/// <summary>
///     THE ARCADE'S HIGH SCORE TABLE (<c>TABLE</c>, notes §98, §123) — RRTABLE's <c>TABLE</c>, drawn at
///     its own cursors, in its own fonts and colours:
///     <list type="bullet">
///         <item>"ROBOTRON HEROES" (palette index 7) over TODAY'S list at the ROM's (53, 37);</item>
///         <item>
///             TODAY'S ten rows in the LARGE font, 5 per column × 2 columns, from
///             (26, 53), 9 rows / 52 columns apart — each row " N) XXX  1234567";
///         </item>
///         <item>"ALL TIME HEROES" (palette index 7) at (53, 110);</item>
///         <item>
///             the operator's top entry at (21, 122) in $AA/$DD (the ROM's SECOND colour
///             pair, which the all-time list below it shares) as "( NAME ) 1234567";
///         </item>
///         <item>
///             the ALL-TIME thirty-six rows in the SMALL font, 12 per column ×
///             3 columns, from (20, 136), 7 rows / 40 columns apart, ranks 2-37;
///         </item>
///         <item>
///             a hatched frame in palette index 8 between the ROM's corners, drawn the way the ROM
///             draws it — see <see cref="HighScoreFrameAnimation" /> and <see cref="DrawFrame" />
///             (<c>FRAMER</c> grows it, then an erase pass in black leaves the band);
///         </item>
///         <item>
///             and the page's own colour processes, which are what make the arcade's page
///             move: <see cref="HighScorePalette" /> cycles the wall's palette index through COLTAB, ramps
///             the two lists and their highlights, and drags the headers along a palette index behind.
///         </item>
///     </list>
///     A row whose score is one of the scores this session just posted is drawn in
///     the highlight colour — the ROM's <c>CLSET</c> test against <c>ZP1SCR</c>/
///     <c>ZP2SCR</c>, which is how the player finds their own entry.
///     It holds for 600 fiftieths of a second (12 s) and then, exactly as the ROM does, waits
///     for any switch/start press — up to another 255 × 4 frames — before handing
///     on to the screen it was given, which in the arcade is always the title page (<c>FAMPAG</c>).
///     Port only: the page draws the table it is given, and the title it is given above its frame, if any. When it is
///     given a background (<see cref="IPageBackground" />), the background moves from the moment the frame is finished,
///     drawn behind everything, and every line of text sits on a black backing so that nothing behind it can cross a
///     letter. It knows nothing of game styles (see <see cref="HighScorePages" />).
/// </summary>
public sealed class HighScoreTableState : IClosableGameState, IAttractState
{
    /// <summary>The gap between a line of text and the edge of the black backing under it, in port pixels.</summary>
    private const int TextBackingPadding = 2;

    private readonly IPageBackground? _background;
    private readonly Func<IGameState> _createNextScreen;
    private readonly HighScoreFrameAnimation _highScoreFrameAnimation = new();
    private readonly HighScorePageHold _highScorePageHold = new();
    private readonly HighScorePalette _highScorePalette = new();
    private readonly HighScorePrintSequence _highScorePrintSequence = new();
    private readonly HighScoreStore _highScoreStore;
    private readonly HighScoreTable _highScoreTable;
    private readonly IPlayerInputSource _playerInputSource;
    private readonly int[] _postedScores;
    private readonly TextureSet _textureSet;
    private readonly string? _title;
    private bool _rampsStarted;

    /// <summary>Creates the table screen for the scores this session just offered.</summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="highScorePageParams">Where the table is kept, and the title over the page's frame.</param>
    /// <param name="createNextScreen">Makes the screen the page hands on to when it is done.</param>
    /// <param name="postedScores">
    ///     The scores this session just offered to the table (highest first) — the
    ///     ROM's <c>ZP1SCR</c>/<c>ZP2SCR</c> at <c>CLSET</c> time: their rows are
    ///     highlighted. Empty when the table is reached from the attract cycle.
    /// </param>
    /// <param name="highScoreTable">
    ///     The table to draw. The score ceremony hands over the very table it has just written the
    ///     session's scores into, because TODAY's list is deliberately NOT persisted (the ROM reloads it
    ///     from <c>TODTAB</c> at power-up) and a reload would lose the scores just posted. Null loads it
    ///     from the store, which is what the attract cycle and the Insert dev key want.
    /// </param>
    /// <param name="isCelebrating">
    ///     True when the page follows a game that has just put a score into the table: only then does the page's celebration
    ///     background (<see cref="HighScorePageParams.CreateCelebrationBackground" />) move behind it.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="highScorePageParams" /> or <paramref name="createNextScreen" /> is null.</exception>
    public HighScoreTableState(GameStateParams gameStateParams, HighScorePageParams highScorePageParams,
        Func<IGameState> createNextScreen, IReadOnlyList<int>? postedScores = null, HighScoreTable? highScoreTable = null,
        bool isCelebrating = false)
    {
        ArgumentNullException.ThrowIfNull(highScorePageParams);
        ArgumentNullException.ThrowIfNull(createNextScreen);

        _playerInputSource = gameStateParams.PlayerInputSource;
        _textureSet = gameStateParams.TextureSet;
        _highScoreStore = highScorePageParams.HighScoreStore;
        _title = highScorePageParams.Title;
        _background = isCelebrating ? highScorePageParams.CreateCelebrationBackground?.Invoke(gameStateParams.Random) : null;
        _createNextScreen = createNextScreen;
        _postedScores = [.. postedScores ?? []];
        _highScoreTable = highScoreTable ?? _highScoreStore.Load();

        // The ROM's own score processing (EGSUB) has already happened by the time
        // the table is drawn; a save here is the CMOS write.
        _highScoreStore.Save(_highScoreTable);

        // RRTABLE's TABLE starts the page's colour processes before it draws anything
        // (MAKP LOOPP comes first, the other four after the lists are printed).
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _highScorePalette.Start(palette);
    }

    /// <summary>What moves behind the page, or null for nothing (test hook).</summary>
    internal IPageBackground? Background => _background;

    /// <summary>The title drawn above the page's frame, or null for none (test hook).</summary>
    internal string? Title => _title;

    /// <summary>Puts the palette entries the table's pulsing colours took over back on the game's usual colours.</summary>
    public void Close()
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _highScorePalette.Stop(palette);
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _background?.Draw(spriteBatch, _textureSet.BlitterDraw);
        DrawFrame(spriteBatch);

        // Nothing but the wall until the frame's passes have finished, then the page
        // prints itself in the ROM's own order: today's list, the top entry, the
        // all-time list, the headers (PRJNK + TABLE + SCRMES).
        DrawTodayList(spriteBatch, _highScorePrintSequence.TodayRows);

        if (_highScorePrintSequence.TopPrinted)
            DrawTopEntry(spriteBatch);

        DrawAllTimeList(spriteBatch, _highScorePrintSequence.AllTimeRows);

        if (_highScorePrintSequence.HeadersPrinted)
        {
            DrawHeader(spriteBatch, "ROBOTRON HEROES", HighScoreTableLayout.TodayHeaderRow);
            DrawHeader(spriteBatch, "ALL TIME HEROES", HighScoreTableLayout.AllTimeHeaderRow);
            DrawTitle(spriteBatch);
        }
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        // The switches are only READ after the 600-frame hold (TAB888 has no check),
        // but polling every tick keeps the input source's own edge state moving.
        var playerInputState = _playerInputSource.Poll();

        _highScoreFrameAnimation.Tick();
        if (_highScoreFrameAnimation.IsFinished())
            _background?.Update();

        // RRTABLE's order: FRAMER draws the wall on an EMPTY page (SCRCLR ran before
        // TABORG), and only when it returns does PRJNK print the lists four rows a ROM
        // frame, then the top entry, then the headers — and only THEN do the four ramp
        // processes start and the 600-frame hold begin (notes §98.6).
        _highScorePrintSequence.Tick(_highScoreFrameAnimation.IsFinished(), _highScoreTable.Today.Count, _highScoreTable.AllTime.Count);

        if (_highScorePrintSequence.IsDone())
        {
            if (!_rampsStarted)
            {
                _rampsStarted = true;
                if (_textureSet.BlitterDraw.GamePalette is { } livePalette)
                    _highScorePalette.StartRamps(livePalette);
            }

            // TAB888's 200 x NAP 3 with NO switch check at all, then TAB777/TAB999 —
            // which leave the moment the switches are CLEAR and are delayed, not
            // shortened, by a switch that is held (see HighScorePageHold).
            if (_highScorePageHold.Tick(AnySwitchHeld(playerInputState)))
            {
                Leave(gameStateManager);
                return;
            }
        }

        if (_textureSet.BlitterDraw.GamePalette is { } live)
            _highScorePalette.Update(live);
    }

    /// <summary>Makes the screen the page hands on to when it is done.</summary>
    internal IGameState CreateNextScreen()
    {
        return _createNextScreen();
    }

    /// <summary>
    ///     The ROM's PIA read at TAB999: PIA-B's two bits <c>OR</c> the whole of PIA-A, so
    ///     any switch at all counts — either stick, either fire button, START 1 or START 2.
    ///     A SET bit is a PRESSED switch (the $3031 movement table), and the port's own
    ///     test keys (P) are not arcade switches, so they do not hold the page up.
    /// </summary>
    private static bool AnySwitchHeld(PlayerInputState playerInputState)
    {
        return playerInputState.FireHeld
               || playerInputState.StartOnePlayerHeld
               || playerInputState.StartTwoPlayersHeld
               || playerInputState.MoveDirection != IntVector2.Zero
               || playerInputState.ShootDirection != IntVector2.Zero;
    }

    private static int GetColumnX(int column)
    {
        return HudLayout.ToPortColumnX(column);
    }

    /// <summary>The rank at the start of a row as the ROM prints it: the number, ')' and a space.</summary>
    private static string GetRankText(int rank)
    {
        return $"{rank}) ";
    }

    private static int GetRowY(int row)
    {
        return HudLayout.ToPortY(row);
    }

    private void DrawAllTimeList(SpriteBatch spriteBatch, int printedRows)
    {
        var entries = _highScoreTable.AllTime;

        for (var rank = 2;
             rank <= HighScoreTableLayout.AllTimeRows + 1 && rank - 2 < entries.Count && rank - 1 <= printedRows;
             rank++)
        {
            var (column, row) = HighScoreTableLayout.GetAllTimePosition(rank);
            var x = GetColumnX(column);
            var y = GetRowY(row);
            var paletteIndex = GetPaletteIndex(entries[rank - 2], ScreenTuning.HighScoreAllTimePaletteIndex,
                ScreenTuning.HighScoreAllTimeHighlightPaletteIndex);

            DrawRowBacking(spriteBatch, rank, entries[rank - 2], x, y, HighScoreTableLayout.AllTimeScoreOffsetColumns, false);
            var afterRank = DrawRank(spriteBatch, rank, x, y, paletteIndex, false);
            _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, entries[rank - 2].Initials, afterRank, y, paletteIndex);

            if (entries[rank - 2].Score != 0)
                _textureSet.ArcadeText.DrawSmallTableNumber(
                    spriteBatch,
                    entries[rank - 2].Score,
                    afterRank + ScreenSize.ToPortPixelsFromArcadePixels(HighScoreTableLayout.AllTimeScoreOffsetColumns *
                                                                        2),
                    y,
                    paletteIndex);
        }
    }

    /// <summary>
    ///     The ROM's frame (`FRAMER` → `MARQ`, notes §98.5/§98.7): the hatched band its two passes
    ///     leave behind, drawn STROKE BY STROKE because every stroke has its OWN palette index —
    ///     MARQ's flavour walks down by `$11` a stroke (see
    ///     <see cref="HighScoreTableLayout.GetFrameStrokePaletteIndex" />), so the eight visible strokes are
    ///     palette indices 8…1, so the band carries eight cycling colours at once.
    ///     LOOPP keeps rewriting palette indices 1-8, so all eight stripes cycle together, three frames apart.
    ///     The erase pass paints those same pixels black, so only the strokes above
    ///     <see cref="HighScoreFrameAnimation.GetErasedStroke()" /> are drawn.
    /// </summary>
    private void DrawFrame(SpriteBatch spriteBatch)
    {
        for (var stroke = _highScoreFrameAnimation.GetErasedStroke() + 1; stroke <= _highScoreFrameAnimation.GetDrawnStroke(); stroke++)
            DrawStroke(spriteBatch, stroke);
    }

    /// <summary>One pixel column of the same hatch — the strokes' vertical edges.</summary>
    private void DrawHatchedColumn(SpriteBatch spriteBatch, Color colour, int column, int top, int bottom)
    {
        var portX = HudLayout.ToPortX(column);
        var width = HudLayout.ToPortX(column + 1) - portX;

        for (var y = top; y <= bottom; y++)
        {
            if (!HighScoreTableLayout.IsFramePixelLit(column, y))
                continue;

            var portY = HudLayout.ToPortY(y);
            _textureSet.BlitterDraw.DrawSolidRectangle(
                spriteBatch,
                new Rectangle(portX, portY, width, HudLayout.ToPortY(y + 1) - portY),
                colour);
        }
    }

    /// <summary>One raster row of MARQ's hatch: every other arcade pixel of the run.</summary>
    private void DrawHatchedRow(SpriteBatch spriteBatch, Color colour, int left, int right, int row)
    {
        var top = HudLayout.ToPortY(row);
        var height = HudLayout.ToPortY(row + 1) - top;

        for (var x = left; x <= right; x++)
        {
            if (!HighScoreTableLayout.IsFramePixelLit(x, row))
                continue;

            var portX = HudLayout.ToPortX(x);
            _textureSet.BlitterDraw.DrawSolidRectangle(
                spriteBatch,
                new Rectangle(portX, top, HudLayout.ToPortX(x + 1) - portX, height),
                colour);
        }
    }

    private void DrawHeader(SpriteBatch spriteBatch, string text, int row)
    {
        var x = GetColumnX(HighScoreTableLayout.HeaderColumn);
        var y = GetRowY(row);
        DrawTextBacking(spriteBatch, x, x + MeasureText(text, true), y, true);
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, x, y, ScreenTuning.HighScoreHeaderPaletteIndex);
    }

    /// <summary>
    ///     The ROM's message 111 (`INDMEP`): the rank, ')' and a space. The arcade's
    ///     rows are NOT padded (its 10) sits a glyph further right than its 9)), which
    ///     is what the cabinet shows.
    /// </summary>
    private int DrawRank(SpriteBatch spriteBatch, int rank, int x, int y, int paletteIndex, bool isLarge)
    {
        var text = GetRankText(rank);
        if (isLarge)
            return _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, x, y, paletteIndex);

        return _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, x, y, paletteIndex);
    }

    /// <summary>
    ///     Draws the black backing under one row of a list, from the start of its rank to the end of its initials or of its
    ///     score, whichever reaches further.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="rank">The row's rank.</param>
    /// <param name="highScoreEntry">The row's entry.</param>
    /// <param name="x">Where the row starts, in port pixels.</param>
    /// <param name="y">The top of the row, in port pixels.</param>
    /// <param name="scoreOffsetColumns">How far the score starts after the rank, in the ROM's columns.</param>
    /// <param name="isLarge">True for the large font, false for the small one.</param>
    private void DrawRowBacking(SpriteBatch spriteBatch, int rank, HighScoreEntry highScoreEntry, int x, int y, int scoreOffsetColumns,
        bool isLarge)
    {
        if (_background is null)
            return;

        var afterRank = x + MeasureText(GetRankText(rank), isLarge);
        var right = afterRank + MeasureText(highScoreEntry.Initials, isLarge);
        if (highScoreEntry.Score != 0)
        {
            var scoreRight = afterRank + ScreenSize.ToPortPixelsFromArcadePixels(scoreOffsetColumns * 2) +
                             MeasureText(highScoreEntry.Score.ToString(), isLarge);
            right = Math.Max(right, scoreRight);
        }

        DrawTextBacking(spriteBatch, x, right, y, isLarge);
    }

    /// <summary>
    ///     One MARQ stroke: four hatched edges in that stroke's palette index, each two pixels thick. The
    ///     horizontal edges are the two rows of its top and bottom; the vertical ones are the two
    ///     pixel columns of its left edge and of its right one — which MARQ puts at `RIGHT-1` and
    ///     `RIGHT-2`, one pixel inside the rectangle's own right column: `VHIGH` runs at `RIGHT`
    ///     and lights the HIGH nibble (that byte's left pixel), and `VLOW` at the `DECA`-shifted
    ///     `RIGHT-1` lights the low one (the R5 disassembly's GFLIP case).
    /// </summary>
    private void DrawStroke(SpriteBatch spriteBatch, int stroke)
    {
        var colour = _textureSet.BlitterDraw.GetPaletteIndexColour(HighScoreTableLayout.GetFrameStrokePaletteIndex(stroke));
        var (left, top, right, bottom) = HighScoreTableLayout.GetFrameStroke(stroke);

        DrawHatchedRow(spriteBatch, colour, left, right, top);
        DrawHatchedRow(spriteBatch, colour, left, right, top + 1);
        DrawHatchedRow(spriteBatch, colour, left, right, bottom - 1);
        DrawHatchedRow(spriteBatch, colour, left, right, bottom);
        DrawHatchedColumn(spriteBatch, colour, left, top, bottom);
        DrawHatchedColumn(spriteBatch, colour, left + 1, top, bottom);
        DrawHatchedColumn(spriteBatch, colour, right - 2, top, bottom);
        DrawHatchedColumn(spriteBatch, colour, right - 1, top, bottom);
    }

    /// <summary>
    ///     Draws a black box under a line of text that is about to be drawn, a little bigger than the text on every side, so
    ///     that the page's background never crosses a letter. A page with no background draws none.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="left">Where the text starts, in port pixels.</param>
    /// <param name="right">Where the text ends, in port pixels.</param>
    /// <param name="top">The top of the text, in port pixels.</param>
    /// <param name="isLarge">True for the large font, false for the small one.</param>
    private void DrawTextBacking(SpriteBatch spriteBatch, int left, int right, int top, bool isLarge)
    {
        if (_background is null)
            return;

        var glyphTextures = isLarge ? _textureSet.FontLargeTextures : _textureSet.FontSmallTextures;
        var height = ScreenSize.ToPortPixelsFromArcadePixels(glyphTextures[0].Height);
        var bounds = new Rectangle(left - TextBackingPadding, top - TextBackingPadding, right - left + (2 * TextBackingPadding),
            height + (2 * TextBackingPadding));
        _textureSet.BlitterDraw.DrawSolidRectangle(spriteBatch, bounds, Color.Black);
    }

    /// <summary>
    ///     Draws the page's title, if it was given one, in the large font and the headers' colour, in the middle of the
    ///     strip above the frame. It goes up with the headers. Port only.
    /// </summary>
    private void DrawTitle(SpriteBatch spriteBatch)
    {
        if (_title is null)
            return;

        var width = MeasureText(_title, true);
        var x = (ScreenSize.Width - width) / 2;
        var y = GetRowY(HighScoreTableLayout.TitleRow);
        DrawTextBacking(spriteBatch, x, x + width, y, true);
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, _title, x, y, ScreenTuning.HighScoreHeaderPaletteIndex);
    }

    private void DrawTodayList(SpriteBatch spriteBatch, int printedRows)
    {
        var entries = _highScoreTable.Today;

        for (var rank = 1;
             rank <= HighScoreTableLayout.TodayRows && rank <= entries.Count && rank <= printedRows;
             rank++)
        {
            var (column, row) = HighScoreTableLayout.GetTodayPosition(rank);
            var x = GetColumnX(column);
            var y = GetRowY(row);
            var paletteIndex = GetPaletteIndex(entries[rank - 1], ScreenTuning.HighScoreTodayPaletteIndex,
                ScreenTuning.HighScoreTodayHighlightPaletteIndex);

            DrawRowBacking(spriteBatch, rank, entries[rank - 1], x, y, HighScoreTableLayout.TodayScoreOffsetColumns, true);
            var afterRank = DrawRank(spriteBatch, rank, x, y, paletteIndex, true);
            _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, entries[rank - 1].Initials, afterRank, y, paletteIndex);

            // The ROM's fixed offset from the POST-RANK cursor (RRTABLE's
            // `PSHS X` right after the rank message, then `LEAX D,X`): 11 columns
            // in the large font. The initials therefore run INTO that gap, which is
            // exactly what the arcade's rows look like — 3 large glyphs = 21 portX of
            // the 22 portX the offset leaves.
            if (entries[rank - 1].Score != 0)
                _textureSet.ArcadeText.DrawLargeTableNumber(
                    spriteBatch,
                    entries[rank - 1].Score,
                    afterRank + ScreenSize.ToPortPixelsFromArcadePixels(
                        HighScoreTableLayout.TodayScoreOffsetColumns * 2),
                    y,
                    paletteIndex);
        }
    }

    private void DrawTopEntry(SpriteBatch spriteBatch)
    {
        // TABLE: only the initials part is drawn when the CMOS says the player may
        // not see the name (GA2); the port always has a name, so it always prints
        // "( NAME )" then the score.
        var y = GetRowY(HighScoreTableLayout.TopRow);
        var paletteIndex = GetPaletteIndex(_highScoreTable.TopScoreEntry.Score, ScreenTuning.HighScoreAllTimePaletteIndex,
            ScreenTuning.HighScoreAllTimeHighlightPaletteIndex);

        var x = GetColumnX(HighScoreTableLayout.TopColumn);
        var name = _highScoreTable.TopScoreEntry.Name;
        var scoreX = x + MeasureText("(" + name + ")", true) +
                     ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontBlankAdvancePixels);
        DrawTextBacking(spriteBatch, x, scoreX + MeasureText(_highScoreTable.TopScoreEntry.Score.ToString(), true), y, true);
        x = _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, "(", x, y, paletteIndex);
        x = _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, name, x, y, paletteIndex);
        x = _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, ")", x, y, paletteIndex);
        _textureSet.ArcadeText.DrawLargeTableNumber(spriteBatch, _highScoreTable.TopScoreEntry.Score,
            x + ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontBlankAdvancePixels), y, paletteIndex);
    }

    /// <summary>
    ///     ROM `CLSET`: a row holding a score the current players posted is drawn in
    ///     the second colour — but only when the NEXT table entry is not the same
    ///     score, so a repeated score highlights once.
    /// </summary>
    private int GetPaletteIndex(HighScoreEntry highScoreEntry, int normalPaletteIndex, int highlightPaletteIndex)
    {
        return GetPaletteIndex(highScoreEntry.Score, normalPaletteIndex, highlightPaletteIndex);
    }

    private int GetPaletteIndex(int score, int normalPaletteIndex, int highlightPaletteIndex)
    {
        var isPostedScore = score != 0 && _postedScores.Contains(score);
        if (isPostedScore)
            return highlightPaletteIndex;

        return normalPaletteIndex;
    }

    private void Leave(GameStateManager gameStateManager)
    {
        gameStateManager.TransitionTo(CreateNextScreen());
    }

    /// <summary>Gets how wide a line of text is drawn, in port pixels.</summary>
    /// <param name="text">The text.</param>
    /// <param name="isLarge">True for the large font, false for the small one.</param>
    private int MeasureText(string text, bool isLarge)
    {
        var arcadePixels = isLarge ? _textureSet.ArcadeText.MeasureLargeText(text) : _textureSet.ArcadeText.MeasureSmallText(text);
        return ScreenSize.ToPortPixelsFromArcadePixels(arcadePixels);
    }
}
