using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Core.Extensions;
using Robotron2084.Graphics;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Walls;

/// <summary>
///     Keeps the flashes of colour where lasers have run into the wall, draws them, and takes them away when they are
///     done.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>LASDIE</c>, which calls
///             <c>LASDIH</c> for the side walls and <c>LASDIV</c> for the top and bottom
///         </item>
///         <item>Disassembly: <c>LASER_HIT_WALL</c> ($3389), with <c>RESTORE_WALL_VERTICAL</c> ($331C) and <c>RESTORE_WALL_HORIZONTAL</c> ($337A)</item>
///     </list>
///     Where a laser runs off the field, the arcade paints a mark in the wave's laser wall colour (<c>LASCOL</c>), as thick
///     as the wall and 3 arcade pixels along it. After two fiftieths of a second only the middle pixel of the 3 is left,
///     and a fiftieth later that is painted back in the wall's colour (<c>WALCOL</c>) (notes §186).
/// </remarks>
internal sealed class LaserWallFlares
{
    /// <summary>How long a flash is along the wall, in arcade pixels.</summary>
    private const int LengthArcadePixels = 3;

    /// <summary>One arcade pixel, in port pixels.</summary>
    private static readonly int Pixel = ScreenSize.ToPortPixelsFromArcadePixels(1);

    /// <summary>The flashes that are showing.</summary>
    private readonly List<LaserWallFlare> _flares = [];

    /// <summary>The flashes that are showing.</summary>
    public IReadOnlyList<LaserWallFlare> Flares => _flares;

    /// <summary>Puts every flare out at once.</summary>
    public void Clear()
    {
        _flares.Clear();
    }

    /// <summary>Draws the flashes over the wall, in the colour the wave gives them.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set, which draws the solid rectangles.</param>
    /// <param name="waveNumber">The wave, which picks the colour.</param>
    public void Draw(SpriteBatch spriteBatch, TextureSet textureSet, int waveNumber)
    {
        if (_flares.Count == 0)
            return;

        var flareColour = textureSet.BlitterDraw.GetPaletteIndexColour(WavePaletteTables.GetLaserWallPaletteIndex(waveNumber));
        foreach (var flare in _flares)
            textureSet.BlitterDraw.DrawSolidRectangle(spriteBatch, flare.GetVisibleBounds(), flareColour);
    }

    /// <summary>Starts a flash where a laser ran into the wall.</summary>
    /// <param name="laserBounds">The laser's box before the move that took it into the wall.</param>
    /// <param name="direction">The way the laser was going.</param>
    /// <param name="playfieldWall">The wall round the playfield.</param>
    /// <remarks>
    ///     Disassembly: <c>$3324</c> to <c>$3381</c> for the top and bottom walls, where the middle of the flash is 2 arcade
    ///     pixels right of the start of the laser's column, and <c>$32F5</c> to <c>$3321</c> for the side walls, where it is
    ///     on the laser's row.
    /// </remarks>
    public void Spawn(Rectangle laserBounds, Direction8 direction, PlayfieldWall playfieldWall)
    {
        var inner = playfieldWall.PlayfieldBounds;
        var tip = GetTipInWall(laserBounds, direction, inner);
        var isInTopOrBottomWall = tip.Y < inner.Top || tip.Y >= inner.Bottom;
        if (isInTopOrBottomWall)
        {
            Add(GetMiddleInTopOrBottomWall(tip, playfieldWall), new IntVector2(Pixel, 0));
            return;
        }

        Add(GetMiddleInSideWall(tip, playfieldWall), new IntVector2(0, Pixel));
    }

    /// <summary>
    ///     Counts every flash's time down by one tick and takes away the ones that are done. The field does this at the
    ///     start of its tick, so a flash made later in the same tick still lasts its full time.
    /// </summary>
    public void Update()
    {
        for (var i = _flares.Count - 1; i >= 0; i--)
        {
            var flare = _flares[i] with
            {
                RemainingClockUnits = _flares[i].RemainingClockUnits - ArcadeClock.UnitsPerPortTick
            };
            if (flare.RemainingClockUnits <= 0)
                _flares.RemoveAt(i);
            else
                _flares[i] = flare;
        }
    }

    /// <summary>Starts a flash that spreads the same way along the wall on each side of its middle.</summary>
    /// <param name="middle">The box of the flash's middle.</param>
    /// <param name="alongWall">One arcade pixel along the wall.</param>
    private void Add(Rectangle middle, IntVector2 alongWall)
    {
        const int eachSide = (LengthArcadePixels - 1) / 2;
        var full = middle;
        full.Inflate(alongWall.X * eachSide, alongWall.Y * eachSide);
        _flares.Add(new LaserWallFlare(full, middle));
    }

    private static Rectangle GetMiddleInTopOrBottomWall(IntVector2 tip, PlayfieldWall playfieldWall)
    {
        var inner = playfieldWall.PlayfieldBounds;
        var column = ScreenSize.ToWholeColumns(tip.X - inner.X);
        var x = inner.X + ScreenSize.ToPortPixelsFromColumns(column + 1);
        var y = inner.Bottom;
        if (tip.Y < inner.Top)
            y = playfieldWall.GetOuterBounds().Y;

        return new Rectangle(x, y, Pixel, PlayfieldWall.Thickness);
    }

    private static Rectangle GetMiddleInSideWall(IntVector2 tip, PlayfieldWall playfieldWall)
    {
        var inner = playfieldWall.PlayfieldBounds;
        var x = inner.Right;
        if (tip.X < inner.Left)
            x = playfieldWall.GetOuterBounds().X;

        return new Rectangle(x, tip.Y, PlayfieldWall.Thickness, Pixel);
    }

    /// <summary>Follows the front end of a laser, an arcade pixel at a time, until it is in the wall.</summary>
    /// <param name="laserBounds">The laser's box before the move that took it into the wall.</param>
    /// <param name="direction">The way the laser was going.</param>
    /// <param name="playfieldBounds">The inside of the wall.</param>
    /// <returns>The first place outside the playfield that the front end comes to.</returns>
    /// <remarks>Disassembly: <c>$3389</c> to <c>$33B6</c>, which starts from the offsets at <c>$33B8</c> to <c>$33D7</c>.</remarks>
    private static IntVector2 GetTipInWall(Rectangle laserBounds, Direction8 direction, Rectangle playfieldBounds)
    {
        var step = direction.ToIntVector() * Pixel;
        var tip = new IntVector2(laserBounds.X, laserBounds.Y);
        if (step.X > 0)
            tip = tip with { X = laserBounds.Right - ScreenSize.ToPortPixelsFromColumns(1) };
        if (step.Y > 0)
            tip = tip with { Y = laserBounds.Bottom - Pixel };

        do
        {
            tip += step;
        } while (playfieldBounds.Contains(tip.X, tip.Y));

        return tip;
    }
}
