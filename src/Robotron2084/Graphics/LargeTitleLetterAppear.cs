using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>
///     The big ROBOTRON letters coming into view one after another, each pulled together from strips, like an
///     explosion run backwards.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRLOG.ASM</c> <c>WDONE</c> to <c>WDONE1</c>, which stages the appear for each letter
///             eight fiftieths of a second after the last, then waits <c>$20</c> frames for them to finish before the
///             "2084" goes up
///         </item>
///         <item>Disassembly: <c>asm/robomame.asm</c>, the attract-mode appear that <c>AMAP</c> jumps to</item>
///     </list>
///     Each letter is cut into rows that start far apart and close in on the letter's middle row, the way a robot appears
///     at the start
///     of a wave (<see cref="StripEffect" />). The arcade appears the top and the bottom of each letter as two pieces that
///     close in on
///     the same seam, which is the same picture as one fan that closes in on the letter's middle.
/// </remarks>
public sealed class LargeTitleLetterAppear
{
    /// <summary>
    ///     How many fiftieths of a second the last letter is left to finish before whatever comes next (<c>NAP $20,LOGG2</c>). It
    ///     is added to the start time of the last letter to decide when <see cref="IsFinished" /> becomes true.
    /// </summary>
    private const int ArcadeFramesAfterLastLetter = 0x20;

    /// <summary>How many fiftieths of a second pass between one letter starting to appear and the next (<c>WDONE0 NAP 8</c>).</summary>
    private const int ArcadeFramesBetweenLetters = 8;

    private readonly Rectangle _bounds;
    private readonly Texture2D _coreTexture;

    /// <summary>The strips of the letter being drawn. It is kept from draw to draw, so that drawing makes no new list.</summary>
    private readonly List<Strip> _drawStrips = [];

    private readonly StripEffect[] _effects;
    private readonly IReadOnlyList<LetterSpan> _letterSpans;
    private readonly Texture2D _rimTexture;
    private readonly int _spriteHeight;
    private int _clockUnits;

    /// <summary>Makes the appear for a word whose letters have been found.</summary>
    /// <param name="appearParams">The two masks, their size, where each letter sits and where the picture is drawn.</param>
    public LargeTitleLetterAppear(LargeTitleLetterAppearParams appearParams)
    {
        var rimTexture = appearParams.RimTexture;
        var letters = appearParams.Letters;
        _rimTexture = rimTexture;
        _coreTexture = appearParams.CoreTexture;
        _letterSpans = letters;
        _spriteHeight = appearParams.SpriteSize.Y;
        _bounds = new Rectangle(appearParams.Origin.X, appearParams.Origin.Y,
            appearParams.SpriteSize.X * ScreenSize.PortPixelsPerArcadePixel,
            appearParams.SpriteSize.Y * ScreenSize.PortPixelsPerArcadePixel);
        var wholeScreenClip = StripClip.CreateFromPortPixels(new Rectangle(0, 0, ScreenSize.Width, ScreenSize.Height));
        _effects =
        [
            .. letters.Select(letter =>
                StripEffect.CreateAppear(rimTexture, GetLetterBounds(letter), StripFanAxis.Rows, wholeScreenClip))
        ];
    }

    /// <summary>Makes the appear for a word drawn as two white masks, finding its letters from the outline mask.</summary>
    /// <param name="rimTexture">The white mask of the letters' outline.</param>
    /// <param name="coreTexture">The white mask of the letters' body, the same size as the outline.</param>
    /// <param name="origin">Where the whole picture is drawn, in port pixels.</param>
    public static LargeTitleLetterAppear CreateFromMasks(Texture2D rimTexture, Texture2D coreTexture, Point origin)
    {
        var pixels = new Color[rimTexture.Width * rimTexture.Height];
        rimTexture.GetData(pixels);
        var columnHasPixel = new bool[rimTexture.Width];
        for (var index = 0; index < pixels.Length; index++)
            columnHasPixel[index % rimTexture.Width] |= pixels[index].A > 0;

        return new LargeTitleLetterAppear(new LargeTitleLetterAppearParams(rimTexture, coreTexture,
            new Point(rimTexture.Width, rimTexture.Height), FindLetters(columnHasPixel), origin));
    }

    /// <summary>Finds where the letters are across a mask, which are the runs of columns that have something drawn in them.</summary>
    /// <param name="columnHasPixel">For each column of the mask, whether anything is drawn in it.</param>
    /// <returns>The letters, from left to right.</returns>
    public static IReadOnlyList<LetterSpan> FindLetters(IReadOnlyList<bool> columnHasPixel)
    {
        List<LetterSpan> letters = [];
        var column = 0;
        while (column < columnHasPixel.Count)
        {
            var letterEnd = GetLetterEnd(columnHasPixel, column);
            if (letterEnd > column)
                letters.Add(new LetterSpan(column, letterEnd - column));

            column = letterEnd + 1;
        }

        return letters;
    }

    /// <summary>Draws the letters that have started: the settled ones whole, and the one coming in as its strips.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that draws a mask in one colour.</param>
    /// <param name="rimColour">The colour the outline is drawn in, usually a palette entry's (<see cref="BlitterDraw.GetPaletteIndexColour" />).</param>
    /// <param name="coreColour">The colour the body is drawn in.</param>
    public void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw, Color rimColour, Color coreColour)
    {
        var arcadeFrames = GetArcadeFrames();
        for (var index = 0; index < _effects.Length; index++)
        {
            if (arcadeFrames < GetStartFrame(index))
                continue;

            DrawLetter(spriteBatch, blitterDraw, index, rimColour, coreColour);
        }
    }

    /// <summary>Says whether every letter has finished coming in and been left to settle, so the next thing can go up.</summary>
    public bool IsFinished()
    {
        return _letterSpans.Count == 0 || GetArcadeFrames() >= GetStartFrame(_letterSpans.Count - 1) + ArcadeFramesAfterLastLetter;
    }

    /// <summary>Moves on by one port tick.</summary>
    public void Update()
    {
        _clockUnits += ArcadeClock.UnitsPerPortTick;
        var arcadeFrames = GetArcadeFrames();
        for (var index = 0; index < _effects.Length; index++)
            if (arcadeFrames >= GetStartFrame(index))
                _effects[index].Update(new GameTime(), null);
    }

    /// <summary>How many letters have started to appear (test hook).</summary>
    internal int GetStartedLetterCount()
    {
        return Enumerable.Range(0, _letterSpans.Count).Count(index => GetArcadeFrames() >= GetStartFrame(index));
    }

    private static int GetStartFrame(int index)
    {
        return index * ArcadeFramesBetweenLetters;
    }

    /// <summary>Gets the first blank column at or after a column, or the end of the word when there is none.</summary>
    /// <param name="columnHasPixel">For each column of the word, whether it has anything drawn in it.</param>
    /// <param name="start">The column to start from.</param>
    private static int GetLetterEnd(IReadOnlyList<bool> columnHasPixel, int start)
    {
        var column = start;
        while (column < columnHasPixel.Count && columnHasPixel[column])
            column++;

        return column;
    }

    /// <summary>Draws one letter: in strips while it is still appearing, and whole once it has.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">What draws the masks in a colour.</param>
    /// <param name="index">The letter's place in the word.</param>
    /// <param name="rimColour">The outline's colour.</param>
    /// <param name="coreColour">The body's colour.</param>
    private void DrawLetter(SpriteBatch spriteBatch, BlitterDraw blitterDraw, int index, Color rimColour, Color coreColour)
    {
        if (_effects[index].IsAlive())
            DrawStrips(spriteBatch, blitterDraw, index, rimColour, coreColour);
        else
            DrawWhole(spriteBatch, blitterDraw, _letterSpans[index], rimColour, coreColour);
    }

    private void DrawStrips(SpriteBatch spriteBatch, BlitterDraw blitterDraw, int index, Color rimColour, Color coreColour)
    {
        var letter = _letterSpans[index];
        _effects[index].FillStrips(_drawStrips, letter.Width, _spriteHeight);
        foreach (var strip in _drawStrips)
        {
            Rectangle source = new(letter.Start, strip.SourceIndex, letter.Width, 1);
            Rectangle destination = new(
                strip.X * ScreenSize.PortPixelsPerArcadePixel,
                strip.Y * ScreenSize.PortPixelsPerArcadePixel,
                letter.Width * ScreenSize.PortPixelsPerArcadePixel,
                ScreenSize.PortPixelsPerArcadePixel);
            blitterDraw.DrawSpriteSolidPiece(spriteBatch, _rimTexture, source, destination, rimColour);
            blitterDraw.DrawSpriteSolidPiece(spriteBatch, _coreTexture, source, destination, coreColour);
        }
    }

    private void DrawWhole(SpriteBatch spriteBatch, BlitterDraw blitterDraw, LetterSpan letter, Color rimColour, Color coreColour)
    {
        Rectangle source = new(letter.Start, 0, letter.Width, _spriteHeight);
        var destination = GetLetterBounds(letter);
        blitterDraw.DrawSpriteSolidPiece(spriteBatch, _rimTexture, source, destination, rimColour);
        blitterDraw.DrawSpriteSolidPiece(spriteBatch, _coreTexture, source, destination, coreColour);
    }

    private int GetArcadeFrames()
    {
        return _clockUnits / ArcadeClock.UnitsPerArcadeFrame;
    }

    private Rectangle GetLetterBounds(LetterSpan letter)
    {
        return new Rectangle(_bounds.X + (letter.Start * ScreenSize.PortPixelsPerArcadePixel), _bounds.Y,
            letter.Width * ScreenSize.PortPixelsPerArcadePixel, _bounds.Height);
    }
}
