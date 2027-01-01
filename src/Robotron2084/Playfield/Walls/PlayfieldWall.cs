using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Palette;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Walls;

/// <summary>The coloured wall around the play area. It is drawn as four strips, and it tells what is touching it.</summary>
/// <remarks>
///     Everything on the field stays inside <see cref="PlayfieldBounds" />, and the wall fills the space from there out to
///     <see cref="GetOuterBounds()" />.
///     The game passes in the colour the wave's palette gives the wall (<see cref="PlayField.Draw" />). The colour cycle
///     is used only when there is no palette,
///     as in a test.
/// </remarks>
public sealed class PlayfieldWall
{
    /// <summary>
    ///     How thick the wall is, in port pixels. It is added to each side of <see cref="PlayfieldBounds" /> to make
    ///     <see cref="GetOuterBounds()" />.
    /// </summary>
    public static readonly int Thickness =
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.WallThicknessArcadePixels);

    /// <summary>How much lighter than the wall a door's panels are, from 0 (the wall's own colour) to 1 (white).</summary>
    private const float PanelBrightening = 0.35f;

    /// <summary>The four walls, each of which can have doors in it.</summary>
    private static readonly ImmutableArray<WallDoorSide> AllWallDoorSides = [.. Enum.GetValues<WallDoorSide>()];

    /// <summary>The rectangles being drawn. It is kept from draw to draw, so that drawing makes no new list.</summary>
    private readonly List<Rectangle> _drawBuffer = [];

    private readonly Rectangle _playfieldBounds;
    private readonly WallColourCycle _wallColourCycle;

    /// <summary>True once the wall has been taken away (<see cref="Remove" />), so it is no longer drawn.</summary>
    private bool _isRemoved;

    /// <summary>Makes the wall for a play area.</summary>
    /// <param name="playfieldBounds">The play area inside the wall, in port pixels.</param>
    /// <param name="wallColourCycle">The colours the wall cycles through when it is not given one.</param>
    public PlayfieldWall(Rectangle playfieldBounds, WallColourCycle wallColourCycle)
    {
        _playfieldBounds = playfieldBounds;
        _wallColourCycle = wallColourCycle;
    }

    /// <summary>The play area inside the wall, in port pixels. Everything on the field must stay wholly inside it.</summary>
    public Rectangle PlayfieldBounds => _playfieldBounds;

    /// <summary>Draws the wall as four coloured strips, with a gap in a strip where one of its doors is open.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="wallPixelTexture">A single white pixel, which is stretched and tinted to make each strip.</param>
    /// <param name="colourOverride">The colour to draw in, or null to use the wall's own colour cycle.</param>
    /// <param name="doors">
    ///     The doors in the wall (port only, notes §151), or null for none. The two panels of a door are drawn a little lighter
    ///     than the wall, so they read as a door.
    /// </param>
    public void Draw(SpriteBatch spriteBatch, Texture2D wallPixelTexture, Color? colourOverride = null,
        IReadOnlyList<WallDoor>? doors = null)
    {
        if (_isRemoved)
            return;

        var colour = colourOverride ?? _wallColourCycle.CurrentColour;
        var doorList = doors ?? [];

        FillWallPieces(_drawBuffer, doorList);
        DrawRectangles(spriteBatch, wallPixelTexture, colour);

        FillDoorPanels(_drawBuffer, doorList);
        DrawRectangles(spriteBatch, wallPixelTexture, Color.Lerp(colour, Color.White, PanelBrightening));
    }

    /// <summary>The play area and the wall around it, in port pixels.</summary>
    public Rectangle GetOuterBounds()
    {
        return new Rectangle(
            _playfieldBounds.X - Thickness,
            _playfieldBounds.Y - Thickness,
            _playfieldBounds.Width + (2 * Thickness),
            _playfieldBounds.Height + (2 * Thickness));
    }

    /// <summary>Says whether a box overlaps any part of the wall.</summary>
    /// <param name="bounds">The box to test, in port pixels.</param>
    /// <remarks>
    ///     The whole of each strip counts, doors included, open or shut: an open door lets robots in, but nothing on the
    ///     field may walk out through it.
    /// </remarks>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked for everything that moves, on every tick: a LINQ lambda would capture the box and make a delegate each time.")]
    public bool Intersects(Rectangle bounds)
    {
        foreach (var side in AllWallDoorSides)
        {
            if (bounds.Intersects(GetStrip(side)))
                return true;
        }

        return false;
    }

    /// <summary>Takes the wall away. It is not drawn after this.</summary>
    public void Remove()
    {
        _isRemoved = true;
    }

    /// <summary>Moves the wall's colour cycle on by one tick.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void Update(GameTime gameTime)
    {
        _wallColourCycle.Update(gameTime);
    }

    /// <summary>Gets the rectangles of the wall itself: each of the four strips, cut where a door is (test hook).</summary>
    /// <param name="doors">The doors in the wall, no more than one to a side.</param>
    /// <returns>The rectangles, in port pixels.</returns>
    /// <remarks>
    ///     A door cuts out the whole length of its opening, whether it is shut or open. The door's own panels
    ///     (<see cref="GetDoorPanels" />) fill the part that is not yet open.
    /// </remarks>
    internal IReadOnlyList<Rectangle> GetWallPieces(IReadOnlyList<WallDoor> doors)
    {
        var pieces = new List<Rectangle>();
        FillWallPieces(pieces, doors);
        return pieces;
    }

    /// <summary>Gets the rectangles of the two panels of each door: what is left of the shut door after it has slid open (test hook).</summary>
    /// <param name="doors">The doors in the wall.</param>
    /// <returns>The rectangles, in port pixels. A door that is wide open has none.</returns>
    /// <remarks>
    ///     The panels slide apart from the middle of the opening, each into the wall at its own end of the opening, so
    ///     they shorten as the door opens and grow as it shuts.
    /// </remarks>
    internal IReadOnlyList<Rectangle> GetDoorPanels(IReadOnlyList<WallDoor> doors)
    {
        var panels = new List<Rectangle>();
        FillDoorPanels(panels, doors);
        return panels;
    }

    /// <summary>Puts the rectangles of <see cref="GetWallPieces" /> into a list, in place of what it held.</summary>
    /// <param name="pieces">The list to fill.</param>
    /// <param name="doors">The doors in the wall, no more than one to a side.</param>
    private void FillWallPieces(List<Rectangle> pieces, IReadOnlyList<WallDoor> doors)
    {
        pieces.Clear();
        foreach (var side in AllWallDoorSides)
            AddPiecesOfSide(pieces, doors, side);
    }

    /// <summary>Adds the pieces of one side of the wall: what is before, between and after its doors.</summary>
    /// <param name="pieces">The list to add to.</param>
    /// <param name="doors">Every door, on any side.</param>
    /// <param name="side">The side.</param>
    private void AddPiecesOfSide(List<Rectangle> pieces, IReadOnlyList<WallDoor> doors, WallDoorSide side)
    {
        var strip = GetStrip(side);
        var isAlongX = IsAlongX(side);
        var cursor = GetStart(strip, isAlongX);
        for (var i = 0; i < doors.Count; i++)
        {
            var door = doors[i];
            if (door.Side != side)
                continue;

            AddPiece(pieces, strip, isAlongX, cursor, door.GetStart());
            cursor = door.GetEnd();
        }

        AddPiece(pieces, strip, isAlongX, cursor, GetEnd(strip, isAlongX));
    }

    /// <summary>Puts the rectangles of <see cref="GetDoorPanels" /> into a list, in place of what it held.</summary>
    /// <param name="panels">The list to fill.</param>
    /// <param name="doors">The doors in the wall.</param>
    private void FillDoorPanels(List<Rectangle> panels, IReadOnlyList<WallDoor> doors)
    {
        panels.Clear();

        // By index: a foreach over the interface would make an enumerator on every draw.
        for (var i = 0; i < doors.Count; i++)
        {
            var door = doors[i];
            var strip = GetStrip(door.Side);
            var isAlongX = IsAlongX(door.Side);
            var panelLength = (door.GapLength - door.GetOpenLength()) / 2;
            AddPiece(panels, strip, isAlongX, door.GetStart(), door.GetStart() + panelLength);
            AddPiece(panels, strip, isAlongX, door.GetEnd() - panelLength, door.GetEnd());
        }
    }

    /// <summary>Draws the rectangles in the draw buffer in one colour.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="wallPixelTexture">A single white pixel.</param>
    /// <param name="colour">The colour.</param>
    private void DrawRectangles(SpriteBatch spriteBatch, Texture2D wallPixelTexture, Color colour)
    {
        foreach (var rectangle in _drawBuffer)
            spriteBatch.Draw(wallPixelTexture, rectangle, colour);
    }

    /// <summary>Adds the part of a strip between two places along it, if it is not empty.</summary>
    private static void AddPiece(List<Rectangle> pieces, Rectangle strip, bool isAlongX, int from, int to)
    {
        if (to <= from)
            return;

        if (isAlongX)
            pieces.Add(new Rectangle(from, strip.Y, to - from, strip.Height));
        else
            pieces.Add(new Rectangle(strip.X, from, strip.Width, to - from));
    }

    private static int GetEnd(Rectangle strip, bool isAlongX)
    {
        if (isAlongX)
            return strip.Right;

        return strip.Bottom;
    }

    private static int GetStart(Rectangle strip, bool isAlongX)
    {
        if (isAlongX)
            return strip.X;

        return strip.Y;
    }

    /// <summary>Gets whether a side's strip runs along the X axis (the top and bottom walls) rather than the Y axis.</summary>
    private static bool IsAlongX(WallDoorSide side)
    {
        return side is WallDoorSide.North or WallDoorSide.South;
    }

    /// <summary>Gets the strip of wall on one side, in port pixels.</summary>
    /// <param name="side">The side.</param>
    private Rectangle GetStrip(WallDoorSide side)
    {
        var outer = GetOuterBounds();
        return side switch
        {
            WallDoorSide.North => new Rectangle(outer.X, outer.Y, outer.Width, Thickness),
            WallDoorSide.South => new Rectangle(outer.X, outer.Bottom - Thickness, outer.Width, Thickness),
            WallDoorSide.West => new Rectangle(outer.X, _playfieldBounds.Y, Thickness, _playfieldBounds.Height),
            WallDoorSide.East => new Rectangle(outer.Right - Thickness, _playfieldBounds.Y, Thickness, _playfieldBounds.Height),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Not a wall.")
        };
    }
}
