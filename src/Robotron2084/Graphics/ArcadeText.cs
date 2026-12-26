using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Hud;
using Robotron2084.Tuning;

namespace Robotron2084.Graphics;

/// <summary>
///     The arcade's text: its two fonts, printed and measured a glyph at a time, the high score table's number
///     printer, the rub marker and the spare-life icon.
/// </summary>
public sealed class ArcadeText
{
    /// <summary>
    ///     Index into the large font of the ROM's rub marker — the large-font table's own sprite for
    ///     code <c>$5E</c> (notes §116). The initials entry cycles to it to delete a committed letter, and
    ///     no other screen prints that character. Its file keeps the sprite editor's name,
    ///     <c>Font_L_arrowleft</c>, which is the only "arrow" in the ROM's large font.
    /// </summary>
    private const int RubGlyphIndex = 39;

    /// <summary>The gap between a line of text and the edge of the black backing under it, in port pixels.</summary>
    private const int TextBackingPadding = 2;

    private readonly BlitterDraw _blitterDraw;
    private readonly Texture2D[] _fontLargeTextures;
    private readonly Texture2D[] _fontSmallTextures;
    private readonly Texture2D _spareLifeTexture;

    /// <summary>Prints with these fonts through this blitter.</summary>
    /// <param name="blitterDraw">The blitter that draws each glyph.</param>
    /// <param name="fontLargeTextures">The large font's glyphs.</param>
    /// <param name="fontSmallTextures">The small font's glyphs.</param>
    /// <param name="spareLifeTexture">The lives icon.</param>
    public ArcadeText(BlitterDraw blitterDraw, Texture2D[] fontLargeTextures, Texture2D[] fontSmallTextures, Texture2D spareLifeTexture)
    {
        _blitterDraw = blitterDraw;
        _fontLargeTextures = fontLargeTextures;
        _fontSmallTextures = fontSmallTextures;
        _spareLifeTexture = spareLifeTexture;
    }

    /// <summary>
    ///     Index into the small font (or the large font) for an
    ///     ASCII character, or -1 for one the font has no glyph for. The ROM indexes
    ///     its font tables by (ASCII - $30) and substitutes its blank glyph for a
    ///     space, so the table order is '0'-'9', 'A'-'Z', then '(' ')' (':' and the
    ///     arrow exist in the large font only), then the LARGE font's punctuation
    ///     '!' ',' '.' '-' (notes §96 — indices 40-43, appended so nothing moves).
    /// </summary>
    public static int GetGlyphIndex(char c)
    {
        return c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'A' and <= 'Z' => 10 + (c - 'A'),
            '(' => 36,
            ')' => 37,
            ':' => 38,
            '!' => 40,
            ',' => 41,
            '.' => 42,
            '-' => 43,
            _ => -1
        };
    }

    /// <summary>
    ///     Draws a string in the arcade's LARGE font (the score digits, the title
    ///     screen's "ROBOTRON 2084" / "SAVE THE LAST HUMAN FAMILY", notes §94.1) in
    ///     one palette index, returning the X after the last glyph. Glyphs advance
    ///     their width plus <c>HudSmallFontGlyphGapPixels</c>; a space advances the same as
    ///     the small font's blank; an unknown character is skipped.
    /// </summary>
    public int DrawLargeFontText(SpriteBatch spriteBatch, string text, int x, int y, int paletteIndex)
    {
        foreach (var character in text)
        {
            if (character == ' ')
            {
                x += ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontBlankAdvancePixels);
                continue;
            }

            var index = GetGlyphIndex(character);
            if (index < 0 || index >= _fontLargeTextures.Length)
                continue;

            _blitterDraw.DrawGlyphPaletteIndex(spriteBatch, _fontLargeTextures, index, x, y, paletteIndex);
            x += ScreenSize.ToPortPixelsFromArcadePixels(_fontLargeTextures[index].Width +
                                                         HudLayout.HudSmallFontGlyphGapPixels);
        }

        return x;
    }

    /// <summary>
    ///     Draws a string in the large font in a colour that is not one of the palette's, and may be partly see-through. It is
    ///     spaced as <see cref="DrawLargeFontText(SpriteBatch, string, int, int, int)" /> spaces it. Port only.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="text">The string.</param>
    /// <param name="x">Where it starts, in port pixels.</param>
    /// <param name="y">Its top, in port pixels.</param>
    /// <param name="colour">The colour, already multiplied by how solid it is.</param>
    public void DrawLargeFontText(SpriteBatch spriteBatch, string text, int x, int y, Color colour)
    {
        foreach (var character in text)
        {
            if (character == ' ')
            {
                x += ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontBlankAdvancePixels);
                continue;
            }

            var glyphTexture = _fontLargeTextures[GetGlyphIndex(character)];
            var width = ScreenSize.ToPortPixelsFromArcadePixels(glyphTexture.Width);
            var height = ScreenSize.ToPortPixelsFromArcadePixels(glyphTexture.Height);
            _blitterDraw.DrawSpriteStretched(spriteBatch, glyphTexture, new Rectangle(x, y, width, height), colour);
            x += width + ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontGlyphGapPixels);
        }
    }

    /// <summary>
    ///     Draws a number in the large font, much bigger than usual and dim, in the exact middle of an area, for things to be
    ///     drawn over it. Port only.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="number">The number, 0 or more.</param>
    /// <param name="bounds">The area, in port pixels.</param>
    public void DrawBackgroundNumber(SpriteBatch spriteBatch, int number, Rectangle bounds)
    {
        var text = number.ToString();
        var digitBounds = GetBackgroundDigitBounds(text.Length, new Point(_fontLargeTextures[0].Width, _fontLargeTextures[0].Height), bounds);
        for (var index = 0; index < text.Length; index++)
            _blitterDraw.DrawSpriteStretched(spriteBatch, _fontLargeTextures[GetGlyphIndex(text[index])], digitBounds[index], TimeLimitTuning.CountdownColour);
    }

    /// <summary>Gets where each digit of a background number goes (<see cref="DrawBackgroundNumber" />).</summary>
    /// <param name="digitCount">How many digits the number has.</param>
    /// <param name="glyphSize">The size of a digit's sprite, in arcade pixels.</param>
    /// <param name="bounds">The area the number is in the middle of, in port pixels.</param>
    /// <returns>The box of each digit's sprite, from left to right, in port pixels.</returns>
    internal static IReadOnlyList<Rectangle> GetBackgroundDigitBounds(int digitCount, Point glyphSize, Rectangle bounds)
    {
        var pixelSize = ScreenSize.ToPortPixelsFromArcadePixels(TimeLimitTuning.CountdownScale);
        var width = glyphSize.X * pixelSize;
        var height = glyphSize.Y * pixelSize;
        var advance = width + (HudLayout.HudSmallFontGlyphGapPixels * pixelSize);

        // The blank at the right-hand end is not counted, because it would push the digits to the left.
        var inkWidth = (digitCount * advance) - (HudLayout.LargeFontTrailingBlankPixels * pixelSize);
        var left = bounds.X + ((bounds.Width - inkWidth) / 2);
        var top = bounds.Y + ((bounds.Height - height) / 2);
        return [.. Enumerable.Range(0, digitCount).Select(index => new Rectangle(left + (index * advance), top, width, height))];
    }

    /// <summary>The high score table's LARGE-font score (<c>PRSCOR</c> → <c>WRD7V</c>).</summary>
    public int DrawLargeTableNumber(SpriteBatch spriteBatch, int value, int x, int y, int paletteIndex)
    {
        return DrawTableNumber(spriteBatch, _fontLargeTextures, value, x, y, paletteIndex);
    }

    /// <summary>
    ///     Draws the arcade's rub marker — the ROM's own <c>$5E</c> glyph — at (x, y) in one palette index
    ///     (notes §116): what the initials entry shows when the letter in the cursor's cell is the delete
    ///     marker rather than a character.
    /// </summary>
    public void DrawRubMarker(SpriteBatch spriteBatch, int x, int y, int paletteIndex)
    {
        _blitterDraw.DrawGlyphPaletteIndex(spriteBatch, _fontLargeTextures, RubGlyphIndex, x, y, paletteIndex);
    }

    /// <summary>
    ///     Draws a string in the arcade's SMALL font (notes §58.3 — the font every
    ///     ROM message uses, 4x5 glyphs) in one palette index, returning the X after
    ///     the last glyph. Glyphs advance their width + 1 (ROM $6009); a space
    ///     advances 2 px without drawing (the ROM blits its 1-px ':' glyph for a
    ///     space); an unknown character is skipped.
    /// </summary>
    public int DrawSmallFontText(SpriteBatch spriteBatch, string text, int x, int y, int paletteIndex)
    {
        foreach (var character in text)
        {
            if (character == ' ')
            {
                x += ScreenSize.ToPortPixelsFromArcadePixels(HudLayout.HudSmallFontSpaceAdvancePixels);
                continue;
            }

            var index = GetGlyphIndex(character);
            if (index >= 0 && index < _fontSmallTextures.Length)
            {
                _blitterDraw.DrawGlyphPaletteIndex(spriteBatch, _fontSmallTextures, index, x, y, paletteIndex);
                x += ScreenSize.ToPortPixelsFromArcadePixels(_fontSmallTextures[index].Width +
                                                             HudLayout.HudSmallFontGlyphGapPixels);
                continue;
            }

            // The arcade's SMALL font stops at ')' — 38 glyphs: digits, A-Z and the two brackets
            // — so it has no ':' of its own (the ROM's ':' lives in the LARGE font). Rather than
            // drop the character, draw the large font's glyph in its place: that is the arcade's
            // own sprites, and it is why the DEFINE INPUTS page can print "ENTER: SET THE INPUT"
            // (notes §101.11). The colon is one row taller than the capitals, exactly as the two
            // arcade fonts differ.
            if (index >= 0 && index < _fontLargeTextures.Length)
            {
                _blitterDraw.DrawGlyphPaletteIndex(spriteBatch, _fontLargeTextures, index, x, y, paletteIndex);
                x += ScreenSize.ToPortPixelsFromArcadePixels(_fontLargeTextures[index].Width +
                                                             HudLayout.HudSmallFontGlyphGapPixels);
            }
        }

        return x;
    }

    /// <summary>The high score table's SMALL-font score (<c>PRSCOR</c> → <c>WRD5V</c>).</summary>
    public int DrawSmallTableNumber(SpriteBatch spriteBatch, int value, int x, int y, int paletteIndex)
    {
        return DrawTableNumber(spriteBatch, _fontSmallTextures, value, x, y, paletteIndex);
    }

    /// <summary>
    ///     Draws the spare-life (LIVES) icon (notes §58.2) at (x, y), PortPixelsPerArcadePixel x its
    ///     6x8 arcade-pixel size, through the colour-cycle effect so its palette index 11
    ///     body/arms cycle like the arcade's.
    /// </summary>
    public void DrawSpareLife(SpriteBatch spriteBatch, int x, int y)
    {
        _blitterDraw.UsePassThrough();
        spriteBatch.Draw(
            _spareLifeTexture,
            new Rectangle(x, y, ScreenSize.ToPortPixelsFromArcadePixels(_spareLifeTexture.Width),
                ScreenSize.ToPortPixelsFromArcadePixels(_spareLifeTexture.Height)),
            Color.White);
    }

    /// <summary>
    ///     Draws a black box under a line of text that is about to be drawn, a little bigger than the text on every side, so
    ///     that nothing behind it crosses a letter. Port only.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="left">Where the text starts, in port pixels.</param>
    /// <param name="right">Where the text ends, in port pixels.</param>
    /// <param name="top">The top of the text, in port pixels.</param>
    /// <param name="isLarge">True for the large font, false for the small one.</param>
    public void DrawTextBacking(SpriteBatch spriteBatch, int left, int right, int top, bool isLarge)
    {
        var glyphTextures = _fontSmallTextures;
        if (isLarge)
            glyphTextures = _fontLargeTextures;

        var height = ScreenSize.ToPortPixelsFromArcadePixels(glyphTextures[0].Height);
        var bounds = new Rectangle(left, top, right - left, height);
        bounds.Inflate(TextBackingPadding, TextBackingPadding);
        _blitterDraw.DrawSolidRectangle(spriteBatch, bounds, Color.Black);
    }

    /// <summary>The same measurement for the LARGE font (the score's own advance rule).</summary>
    public int MeasureLargeText(string text)
    {
        return MeasureText(_fontLargeTextures, text);
    }

    /// <summary>
    ///     The width of a string in the arcade's SMALL font, in arcade pixels: each glyph advances its own
    ///     width + 1 (the ROM's $6009 rule) and a space advances the blank's 2 (the ROM blits its 1-px
    ///     ':' glyph for a space). The states that CENTRE a line use this rather than assuming a fixed
    ///     advance — the glyph widths differ, and the LARGE font's differ from the small one's.
    /// </summary>
    public int MeasureSmallText(string text)
    {
        var width = 0;
        foreach (var character in text)
            width += GetSmallFontAdvance(character);

        return width;
    }

    /// <summary>
    ///     The high score table's number printer (notes §98.5, from a photo
    ///     of the arcade): the SIGNIFICANT digits only, packed from the cursor — the
    ///     table does NOT use the in-play score display's blanked-leading-zero field
    ///     (a row reads "1) DRJ 52127", not "1) DRJ   52127"), which is what makes the
    ///     rows' digits line up. Returns the X after the number.
    /// </summary>
    private int DrawTableNumber(SpriteBatch spriteBatch, Texture2D[] glyphTextures, int value, int x, int y, int paletteIndex)
    {
        foreach (var digit in ScoreFormatter.GetDigits(value))
        {
            if (digit.Suppressed)
                continue;

            _blitterDraw.DrawGlyphPaletteIndex(spriteBatch, glyphTextures, digit.Value, x, y, paletteIndex);
            x += ScreenSize.ToPortPixelsFromArcadePixels(glyphTextures[digit.Value].Width +
                                                         HudLayout.HudSmallFontGlyphGapPixels);
        }

        return x;
    }

    /// <summary>
    ///     Gets how far <see cref="DrawSmallFontText" /> moves on past a character, in arcade pixels: 2 for a space, a
    ///     glyph's width plus the gap for a small-font glyph or for the large-font glyph drawn in place of a character the
    ///     small font lacks, and 0 for an unknown character.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The advance, in arcade pixels.</returns>
    private int GetSmallFontAdvance(char character)
    {
        if (character == ' ')
            return HudLayout.HudSmallFontSpaceAdvancePixels;

        var index = GetGlyphIndex(character);
        if (index >= 0 && index < _fontSmallTextures.Length)
            return _fontSmallTextures[index].Width + HudLayout.HudSmallFontGlyphGapPixels;

        if (index >= 0 && index < _fontLargeTextures.Length)
            return _fontLargeTextures[index].Width + HudLayout.HudSmallFontGlyphGapPixels;

        return 0;
    }

    private static int MeasureText(Texture2D[] glyphTextures, string text)
    {
        var width = 0;
        foreach (var character in text)
        {
            if (character == ' ')
            {
                width += HudLayout.HudSmallFontBlankAdvancePixels;
                continue;
            }

            var index = GetGlyphIndex(character);
            if (index >= 0 && index < glyphTextures.Length)
                width += glyphTextures[index].Width + HudLayout.HudSmallFontGlyphGapPixels;
        }

        return width;
    }
}
