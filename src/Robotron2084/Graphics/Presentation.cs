using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Graphics;

/// <summary>
///     Fits the canvas into a window's client area: one scale for both axes, centred, black bars where it does not
///     fit.
/// </summary>
/// <remarks>
///     Port-only: the arcade's canvas IS its screen, so it has no fit to choose. The canvas is never
///     stretched — it keeps the shape <see cref="ScreenSize.WidthInArcadePixels" />:
///     <see cref="ScreenSize.HeightInArcadePixels" />
///     gives it. Pure, so any client size can be checked without a graphics device.
/// </remarks>
/// <seealso cref="ScreenSize" />
public static class Presentation
{
    /// <summary>The canvas's destination rect in the client area: scaled uniformly and centred.</summary>
    /// <remarks>
    ///     The leftover on the wider axis is the black bars. The rect starts off-screen (negative)
    ///     when the canvas is larger than the client area, which crops it evenly. <see cref="ScaleMode.FillTrimmed" /> cuts
    ///     off the empty rows this way.
    /// </remarks>
    public static Rectangle CanvasDestination(int clientWidth, int clientHeight, ScaleMode mode)
    {
        var scale = GetScale(clientWidth, clientHeight, mode);
        var width = Math.Max(1, (int)MathF.Round(ScreenSize.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(ScreenSize.Height * scale));
        return new Rectangle((clientWidth - width) / 2, (clientHeight - height) / 2, width, height);
    }

    /// <summary>The uniform scale the canvas is drawn at, for a client area of any size.</summary>
    /// <remarks>
    ///     <see cref="ScaleMode.Integer" /> is the largest whole multiple that fits and never less
    ///     than 1, so a window smaller than the canvas crops it; <see cref="ScaleMode.Fill" /> is the exact
    ///     fraction of the limiting axis. <see cref="ScaleMode.FillTrimmed" /> is the same, but only the rows inside the
    ///     canvas's empty edges have to fit. A client area with no area at all falls back to 1, so nothing here can divide
    ///     by zero.
    /// </remarks>
    public static float GetScale(int clientWidth, int clientHeight, ScaleMode mode)
    {
        if (clientWidth <= 0 || clientHeight <= 0)
            return 1f;

        if (mode == ScaleMode.Integer)
            return ScreenSize.ComputeMaxIntegerScale(clientWidth, clientHeight);

        return Math.Min((float)clientWidth / ScreenSize.Width, (float)clientHeight / GetHeightToFit(mode));
    }

    /// <summary>Gets how much of the canvas's height has to fit in the client area, in port pixels.</summary>
    private static int GetHeightToFit(ScaleMode mode)
    {
        if (mode != ScaleMode.FillTrimmed)
            return ScreenSize.Height;

        var emptyEdgeHeight = HudLayout.ToPortY(HudLayout.EmptyEdgeRows);
        return ScreenSize.Height - (2 * emptyEdgeHeight);
    }
}
