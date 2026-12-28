using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>
///     Works out where the playfield sits on the screen: the arcade's own playfield, in the arcade's screen
///     (<see cref="HudLayout.ArcadeScreen" />), so it is the arcade's size whatever size the port's screen is.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             The playfield is everything between the walls. The arcade draws the left wall in column <c>$06</c>, the right
///             wall in column <c>$90</c>, the top wall in row <c>$17</c> and the bottom wall in row <c>$EB</c>, so the
///             playfield is 274 arcade pixels wide and 211 tall. <see cref="WallLimits" /> says how near to the walls each thing may go.
///         </item>
///         <item>Disassembly: <c>DRAW_BORDER_WALLS</c> (<c>$3526</c>).</item>
///     </list>
/// </remarks>
public static class PlayfieldLayout
{
    /// <summary>The row the bottom wall is drawn in, in arcade pixels down the arcade's screen.</summary>
    private const int BottomWallRow = 0xEB;

    /// <summary>The left edge of the first column inside the left wall, in arcade pixels across the arcade's screen.</summary>
    private const int Left = 0x07 * ScreenSize.ArcadePixelsPerByte;

    /// <summary>The left edge of the right wall, in arcade pixels across the arcade's screen.</summary>
    private const int RightWallLeft = 0x90 * ScreenSize.ArcadePixelsPerByte;

    /// <summary>The first row below the top wall, in arcade pixels down the arcade's screen.</summary>
    private const int TopRow = 0x18;

    /// <summary>Gets the play area inside the wall, in port pixels: the arcade's playfield, where the arcade's screen sits.</summary>
    public static Rectangle GetInnerBounds()
    {
        return HudLayout.ArcadeScreen.ToPortRectangle(new Rectangle(Left, TopRow, RightWallLeft - Left, BottomWallRow - TopRow));
    }
}
