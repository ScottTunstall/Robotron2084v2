using Robotron2084.Core;

namespace Robotron2084.Tuning;

/// <summary>Where the arcade's HUD and on-screen messages sit, and where the arcade's screen sits on the port's.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> <c>DRAW_PLAYER_SCORES</c> (<c>$DC13</c>, called by <c>$34AF</c>) and
///             <c>DRAW_LIVES_REMAINING</c> (<c>$34E0</c>), and the string table at <c>$6291</c>
///         </item>
///     </list>
///     The arcade screen is 304 by 256 pixels: pair-major, 4 bits a pixel, 152 two-pixel columns (<c>mame-notes</c>).
///     The arcade's whole screen is laid out in <see cref="ArcadeScreen" />, centred on the port's screen, so arcade
///     coordinates map to the port screen at <see cref="ScreenSize.PortPixelsPerArcadePixel" /> port pixels each, whatever
///     size the port's screen is.
///     <para>
///         The score for player 1 has its cursor at column 21 (x 42) on row 14, and player 2's at column 85 (x 170) on
///         row 14 (<c>LEAX -$300,X</c> from the <c>$180E</c> and <c>$580E</c> blit destinations). The four BCD score
///         bytes are eight digit places, left to right: 10M (which the arcade masks off but the port draws), 1M, 100k,
///         10k, 1k, 100, 10 and 1. A drawn glyph advances by its width plus 1. A suppressed leading zero advances less
///         (<c>$6128</c>: 4 pixels, and 2 more for the large font).
///     </para>
///     <para>
///         The spare lives sit on row 14, 8 pixels apart, drawn from the 6 by 8 spare-life sprite (<c>$3592</c> and
///         <c>$3596</c>), at most seven. In the arcade the first is at column 46 (x 92) for player 1 and column 110
///         (x 220) for player 2.
///     </para>
///     <para>
///         The current player's score is drawn in a colour-cycling palette index (<c>$AA</c>, the LF process) and
///         everyone else's in another (<c>$11</c>). The wave message "n  WAVE" is string 104, in the small font, at
///         column 62 on row 238 at the bottom of the screen: the number in <c>$AA</c> and " WAVE" in <c>$BB</c>.
///     </para>
///     <para>
///         The small font is the font every arcade message uses (notes §58.3): glyphs 4 by 5 pixels that advance by their
///         width plus 1 (<c>$6009</c>). A suppressed leading zero advances 4 pixels (<c>$6128</c>; the 2 added at
///         <c>$6136</c> is for the large font only). A space is the ROM's 1-pixel colon glyph, so it advances 2 pixels.
///     </para>
///     <para>
///         The messages are ROM strings 103, 75, 40 and 104, with their control codes decoded (notes §58.3).
///     </para>
/// </remarks>
public static class HudLayout
{
    /// <summary>How tall the arcade screen is, in arcade pixels.</summary>
    public const int ArcadeScreenHeight = 256;

    /// <summary>How wide the arcade screen is, in arcade pixels.</summary>
    public const int ArcadeScreenWidth = 304;

    /// <summary>
    ///     How many rows are empty at the top of the arcade's screen, above the score, and at the bottom, below the wave number.
    ///     Full screen may cut them off. Port only.
    /// </summary>
    /// <remarks>A screen that draws in them is an <see cref="States.IUntrimmedState" />.</remarks>
    public const int EmptyEdgeRows = 12;

    /// <summary>The column of the "GAME OVER" message, in arcade pixels.</summary>
    /// <remarks>Original source: <c>RRG23.ASM</c> <c>PLEND</c>, string 40 (<c>GOMP</c>), cursor <c>$3E80</c>.</remarks>
    public const int GameOverMessageColumn = 62;

    /// <summary>The row of the "GAME OVER" message, in arcade pixels.</summary>
    /// <remarks>Original source: <c>RRG23.ASM</c> <c>PLEND</c>, string 40 (<c>GOMP</c>), cursor <c>$3E80</c>.</remarks>
    public const int GameOverMessageRow = 128;

    /// <summary>
    ///     How many seconds "GAME OVER" and the score of a player out of a simultaneous game each stay up, in turn, where
    ///     the score is drawn.
    /// </summary>
    /// <remarks>Port only.</remarks>
    public const int HudGameOverAlternateSeconds = 3;

    /// <summary>The palette index of the "GAME OVER" of a player out of a simultaneous game: white.</summary>
    /// <remarks>Port only. Entry 9 is the arcade's fixed white (<c>$FF</c>).</remarks>
    public const int HudGameOverPaletteIndex = 9;

    /// <summary>The arcade byte column of the first spare life of player 1.</summary>
    /// <remarks>
    ///     The arcade's column is 46, right behind a seven-digit score. An eight-digit score is 7 pixels longer, so the
    ///     port moves both rows of spare-life icons 4 columns (8 pixels) to the right (notes §139).
    /// </remarks>
    public const int HudLivesOriginColumnP1 = 50;

    /// <summary>The arcade byte column of the first spare life of player 2.</summary>
    /// <remarks>The arcade's column is 110. See <see cref="HudLivesOriginColumnP1" />.</remarks>
    public const int HudLivesOriginColumnP2 = 114;

    /// <summary>How far apart the spare life icons are, in arcade pixels.</summary>
    /// <remarks>Disassembly: <c>DRAW_LIVES_REMAINING</c> (<c>$34E0</c>), <c>ADDA #$04</c> at <c>$3506</c>, which is 4 byte columns.</remarks>
    public const int HudLivesPitchPixels = 8;

    /// <summary>The most spare lives the HUD shows.</summary>
    /// <remarks>Original source: <c>MANDSV</c>, "MAX OF 7".</remarks>
    public const int HudMaxSpareLives = 7;

    /// <summary>How far above the top of the wall the HUD is drawn, in arcade pixels.</summary>
    /// <remarks>
    ///     The ROM draws the whole HUD on row 14 (<c>col*256 + 14</c>) while the top wall sits on row 22, which is eight
    ///     rows above the wall, so the 8-row spare-life icons finish on row 21, exactly next to the wall. The port
    ///     measures its HUD row from the wall, which gives the same row.
    /// </remarks>
    public const int HudRowAboveWallPixels = 8;

    /// <summary>How far the cursor moves on past a suppressed leading zero of a score, in arcade pixels.</summary>
    /// <remarks>Disassembly: <c>$6128</c> and <c>$6136</c>, which are 4 and then 2 more for the large font.</remarks>
    public const int HudScoreBlankAdvancePixels = 6;

    /// <summary>How far the cursor moves on past a drawn digit of a score, in arcade pixels.</summary>
    /// <remarks>Disassembly: <c>$6009</c>, the glyph width plus 1.</remarks>
    public const int HudScoreDigitAdvancePixels = 7;

    /// <summary>The arcade byte column of player 1's score.</summary>
    public const int HudScoreOriginColumnP1 = 21;

    /// <summary>The arcade byte column of player 2's score, which is player 1's plus 64.</summary>
    /// <remarks>Original source: <c>P2ORG</c> minus <c>P1ORG</c>.</remarks>
    public const int HudScoreOriginColumnP2 = 85;

    /// <summary>The palette index of the current player's score.</summary>
    /// <remarks>Disassembly: <c>DRAW_PLAYER_SCORES</c>, <c>$DC19</c>: <c>$AA</c>, the LF process.</remarks>
    public const int HudScorePaletteIndexCurrent = 10;

    /// <summary>The palette index of a score that is not the current player's.</summary>
    /// <remarks>Disassembly: <c>DRAW_PLAYER_SCORES</c> (<c>$DC13</c>): <c>$11</c>.</remarks>
    public const int HudScorePaletteIndexIdle = 1;

    /// <summary>How far the cursor moves on past a suppressed leading zero in the small font, in arcade pixels.</summary>
    /// <remarks>Disassembly: <c>$6128</c>. The 2 added at <c>$6136</c> is for the large font only.</remarks>
    public const int HudSmallFontBlankAdvancePixels = 4;

    /// <summary>The gap between one small font glyph and the next, in arcade pixels.</summary>
    /// <remarks>Disassembly: <c>$6009</c>, where a glyph advances by its width plus 1.</remarks>
    public const int HudSmallFontGlyphGapPixels = 1;

    /// <summary>How far the cursor moves on past a space in the small font, in arcade pixels.</summary>
    /// <remarks>A space is the ROM's 1-pixel colon glyph, so it advances 2 pixels.</remarks>
    public const int HudSmallFontSpaceAdvancePixels = 2;

    /// <summary>The gap between the wave number and the word WAVE, in arcade pixels.</summary>
    /// <remarks>Original source: string 104, <c>MOVE_CURSOR_REL +$03</c>, which is 3 bytes.</remarks>
    public const int HudWaveNumberGapPixels = 6;

    /// <summary>The column of "BONUS WAVE", which is further left than the ordinary wave message because it is longer.</summary>
    /// <remarks>Port only.</remarks>
    public const int HudBonusWaveTextColumn = 57;

    /// <summary>The column of the wave message, in arcade pixels.</summary>
    /// <remarks>Original source: string 104, cursor <c>$3EEE</c>.</remarks>
    public const int HudWaveTextColumn = 62;

    /// <summary>The palette index of the wave message.</summary>
    /// <remarks>Original source: string 104, colour <c>$BB</c>.</remarks>
    public const int HudWaveTextPaletteIndex = 0x0B;

    /// <summary>The row of the wave message, in arcade pixels.</summary>
    /// <remarks>Original source: string 104, cursor <c>$3EEE</c>, which leaves one empty row below the bottom wall.</remarks>
    public const int HudWaveTextRow = 238;

    /// <summary>
    ///     How much of a large font line's measured width is blank at its right-hand end, in arcade pixels: the last column
    ///     of the last letter's sprite, and the gap after it.
    /// </summary>
    public const int LargeFontTrailingBlankPixels = 2;

    /// <summary>The row of the "PLAYER n GAME OVER" message, in arcade pixels.</summary>
    /// <remarks>Original source: string 75, cursor <c>$3E86</c>.</remarks>
    public const int PlayerGameOverMessageRow = 134;

    /// <summary>The column of the "PLAYER n" message at a turn start, in arcade pixels.</summary>
    /// <remarks>Original source: string 103, cursor <c>$3F7A</c>.</remarks>
    public const int PlayerTurnMessageColumn = 63;

    /// <summary>The row of the "PLAYER n" message at a turn start, in arcade pixels.</summary>
    /// <remarks>Original source: string 103, cursor <c>$3F7A</c>.</remarks>
    public const int PlayerTurnMessageRow = 122;

    /// <summary>The arcade's screen, centred on the port's: everything laid out in arcade coordinates is drawn in it.</summary>
    public static ScreenArea ArcadeScreen { get; } = new(ArcadeScreenWidth, ArcadeScreenHeight);

    /// <summary>
    ///     An arcade COLUMN to the port screen's x — a column is <see cref="ScreenSize.ArcadePixelsPerByte" /> arcade
    ///     pixels.
    /// </summary>
    public static int ToPortColumnX(int column)
    {
        return ToPortX(column * ScreenSize.ArcadePixelsPerByte);
    }

    /// <summary>An arcade screen x (of 304) on the port screen: its place in <see cref="ArcadeScreen" />.</summary>
    public static int ToPortX(int arcadePx)
    {
        return ArcadeScreen.ToPortX(arcadePx);
    }

    /// <summary>An arcade screen y (of 256) on the port screen: its place in <see cref="ArcadeScreen" />.</summary>
    public static int ToPortY(int arcadePx)
    {
        return ArcadeScreen.ToPortY(arcadePx);
    }
}
