using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Tuning;

namespace Robotron2084.Graphics;

/// <summary>
///     The border of 28 moving Williams "W" logos on the attract page (ROM <c>$87D6</c> onward, R5): a screen of arcade
///     pixels the W is blitted into and erased from exactly as the ROM does, so the overlaps between one lap and the next
///     come out as they do on the cabinet.
/// </summary>
/// <remarks>
///     <para>
///         The first phase (<c>$87D9</c>) draws the ring: one W every four fiftieths of a second along
///         <see cref="WilliamsLogoPath" />,
///         28 of them. The second (<c>$88CD</c>) keeps the ring moving: 50 times a second it takes six of the 28 W palette indices
///         in
///         turn, erases that slot's last W and draws it again at the next place on the path, in the path's next colour.
///         It runs for <see cref="MovingArcadeFrames" /> fiftieths of a second.
///     </para>
///     <para>
///         The ROM waits for the video beam to clear a W's rows before it redraws it (<c>$88EF</c>, to avoid tearing). The
///         port draws a whole frame at once, so it does not wait.
///     </para>
/// </remarks>
public sealed class WilliamsLogoBorder
{
    /// <summary>
    ///     The screen the W is blitted into, in arcade pixels: the ROM's 304x256. It is multiplied by
    ///     <see cref="Height" /> to give the size of <see cref="_paletteIndices" />.
    /// </summary>
    public const int Width = HudLayout.ArcadeScreenWidth;

    /// <summary>
    ///     The screen's height in arcade pixels. It is multiplied by <see cref="Width" /> to give the size of
    ///     <see cref="_paletteIndices" />.
    /// </summary>
    private const int Height = HudLayout.ArcadeScreenHeight;

    /// <summary>
    ///     ROM <c>$87E9</c>: the first phase draws a W every this many fiftieths of a second. One less than this is the
    ///     value <see cref="_sleepArcadeFrames" /> is set to after each draw, and it then counts down.
    /// </summary>
    private const int DrawIntervalArcadeFrames = 4;

    /// <summary>
    ///     ROM <c>$8960</c>: a slot's W is at this column until it has drawn one (nothing is there)... It is stored in
    ///     <see cref="_logoPositions" />, with <see cref="EmptySlotRow" />, to mark a slot that has no logo in it.
    /// </summary>
    private const int EmptySlotColumn = 0x13;

    /// <summary>
    ///     ROM <c>$8960</c>: ...and at this row. It is stored in <see cref="_logoPositions" />, with
    ///     <see cref="EmptySlotColumn" />, to mark a slot that has no logo in it.
    /// </summary>
    private const int EmptySlotRow = 0xAF;

    /// <summary>
    ///     ROM <c>$87D9</c>: the W's on the screen, and so the palette indices of the second phase. It is the size of
    ///     <see cref="_logoPositions" />.
    /// </summary>
    private const int LogoCount = 28;

    /// <summary>ROM <c>$88DB</c>: the second phase moves this many W's each fiftieth of a second.</summary>
    private const int MovesPerArcadeFrame = 6;

    /// <summary>
    ///     ROM <c>$88D6</c>: the second phase runs for this many fiftieths of a second (704). It is the value
    ///     <see cref="_movingFramesRemaining" /> is set to when the logos start to move, and it then counts down.
    /// </summary>
    private const int MovingArcadeFrames = 0x02C0;

    private readonly (int Column, int Row)[] _logoPositions = new (int, int)[LogoCount];
    private readonly SpriteMask _logoSpriteMask;
    private readonly byte[] _paletteIndices = new byte[Width * Height];
    private readonly WilliamsLogoPath _williamsLogoPath = new();
    private int _clockUnits;
    private int _drawnLogoCount;
    private bool _isFirstMove;
    private bool _isMoving;
    private int _logoIndex;
    private int _movingFramesRemaining;
    private int _sleepArcadeFrames;

    /// <summary>Starts the ring from nothing.</summary>
    public WilliamsLogoBorder(SpriteMask logoSpriteMask)
    {
        _logoSpriteMask = logoSpriteMask;
    }

    /// <summary>Which palette index each arcade pixel of the screen holds; 0 is empty.</summary>
    public IReadOnlyList<byte> Pixels => _paletteIndices;

    /// <summary>Draws the ring in each pixel's palette index, the screen's arcade pixels mapped to the canvas as the HUD's are.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that fills the runs and looks the palette indices' colours up.</param>
    public void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
    {
        for (var y = 0; y < Height; y++)
            DrawRow(spriteBatch, blitterDraw, y);
    }

    /// <summary>True once the second phase has run its course; the ROM then goes on to the next page.</summary>
    public bool IsFinished()
    {
        return _isMoving && _movingFramesRemaining <= 0;
    }

    /// <summary>Advances by one port tick (a fiftieth of a second is 6/5 of one).</summary>
    public void Tick()
    {
        _clockUnits += ArcadeClock.UnitsPerPortTick;
        while (_clockUnits >= ArcadeClock.UnitsPerArcadeFrame)
        {
            _clockUnits -= ArcadeClock.UnitsPerArcadeFrame;
            AdvanceArcadeFrame();
        }
    }

    /// <summary>Draws one row, each run of pixels of one colour as a single rectangle.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">What draws a solid rectangle, and knows the palette.</param>
    /// <param name="y">The row, in arcade pixels.</param>
    private void DrawRow(SpriteBatch spriteBatch, BlitterDraw blitterDraw, int y)
    {
        var top = HudLayout.ToPortY(y);
        var bottom = HudLayout.ToPortY(y + 1);
        var x = 0;
        while (x < Width)
        {
            var paletteIndex = _paletteIndices[(y * Width) + x];
            var runEnd = GetRunEnd(x, y);
            if (paletteIndex != 0)
            {
                var left = HudLayout.ToPortX(x);
                Rectangle runBounds = new(left, top, HudLayout.ToPortX(runEnd) - left, bottom - top);
                blitterDraw.DrawSolidRectangle(spriteBatch, runBounds, blitterDraw.GetPaletteIndexColour(paletteIndex));
            }

            x = runEnd;
        }
    }

    /// <summary>Gets where the run of pixels of one colour that starts at a pixel ends.</summary>
    /// <param name="x">The first pixel of the run.</param>
    /// <param name="y">The row it is on.</param>
    /// <returns>The first pixel after the run.</returns>
    private int GetRunEnd(int x, int y)
    {
        var paletteIndex = _paletteIndices[(y * Width) + x];
        var runEnd = x + 1;
        while (runEnd < Width && _paletteIndices[(y * Width) + runEnd] == paletteIndex)
            runEnd++;

        return runEnd;
    }

    private void AdvanceArcadeFrame()
    {
        if (_sleepArcadeFrames > 0)
        {
            _sleepArcadeFrames--;
            return;
        }

        if (!_isMoving)
            DrawNextOfTheRing();
        else if (_movingFramesRemaining > 0)
            MoveSomeLogos();
    }

    /// <summary>ROM <c>$8A19</c>: the W's shape in one palette index; palette index 0 erases it.</summary>
    private void Blit(int column, int row, int paletteIndex)
    {
        var left = column * ScreenSize.ArcadePixelsPerByte;
        var rows = Math.Min(_logoSpriteMask.Height, Height - row);
        for (var logoRow = 0; logoRow < rows; logoRow++)
            BlitRow(left, row, logoRow, paletteIndex);
    }

    /// <summary>Draws one row of a logo into the picture, up to the picture's right edge.</summary>
    /// <param name="left">Where the logo's left edge is, in arcade pixels.</param>
    /// <param name="top">Where the logo's top edge is.</param>
    /// <param name="logoRow">The row of the logo, counting from 0 at its top.</param>
    /// <param name="paletteIndex">The colour to draw it in.</param>
    private void BlitRow(int left, int top, int logoRow, int paletteIndex)
    {
        var columns = Math.Min(_logoSpriteMask.Width, Width - left);
        for (var logoColumn = 0; logoColumn < columns; logoColumn++)
        {
            if (_logoSpriteMask.IsOpaque(logoColumn, logoRow))
                _paletteIndices[((top + logoRow) * Width) + left + logoColumn] = (byte)paletteIndex;
        }
    }

    /// <summary>ROM <c>$87DF</c>: draw a W, step the path, sleep; after the 28th the ring starts moving.</summary>
    private void DrawNextOfTheRing()
    {
        if (_drawnLogoCount == LogoCount)
        {
            StartMoving();
            return;
        }

        Blit(_williamsLogoPath.Column, _williamsLogoPath.Row, _williamsLogoPath.GetPaletteIndex());
        _williamsLogoPath.Step();
        _drawnLogoCount++;
        _sleepArcadeFrames = DrawIntervalArcadeFrames - 1;
    }

    /// <summary>ROM <c>$88E5</c>: one fiftieth of a second of the second phase.</summary>
    private void MoveSomeLogos()
    {
        for (var move = 0; move < MovesPerArcadeFrame; move++)
        {
            if (_isFirstMove)
            {
                _isFirstMove = false;
            }
            else
            {
                _williamsLogoPath.Step();
                _logoIndex = (_logoIndex + 1) % LogoCount;
            }

            var (column, row) = _logoPositions[_logoIndex];
            Blit(column, row, 0);
            Blit(_williamsLogoPath.Column, _williamsLogoPath.Row, _williamsLogoPath.GetPaletteIndex());
            _logoPositions[_logoIndex] = (_williamsLogoPath.Column, _williamsLogoPath.Row);
        }

        _movingFramesRemaining--;
    }

    /// <summary>ROM <c>$88CD</c>: the path starts again, every palette index is empty, and the first move is made at once.</summary>
    private void StartMoving()
    {
        _williamsLogoPath.Reset();
        Array.Fill(_logoPositions, (EmptySlotColumn, EmptySlotRow));
        _logoIndex = 0;
        _isMoving = true;
        _isFirstMove = true;
        _movingFramesRemaining = MovingArcadeFrames;
        MoveSomeLogos();
    }
}
