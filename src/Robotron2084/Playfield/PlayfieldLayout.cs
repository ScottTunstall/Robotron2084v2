using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>Works out where the playfield sits on the screen.</summary>
public static class PlayfieldLayout
{
    // Both members below are methods, so nothing here depends on the order static fields are set up in.

    /// <summary>Gets the play area inside the wall, which is the screen less the gap on every side.</summary>
    public static Rectangle GetInnerBounds()
    {
        return new Rectangle(GetMargin(), GetMargin(), ScreenSize.Width - (2 * GetMargin()),
            ScreenSize.Height - (2 * GetMargin()));
    }

    /// <summary>The gap between the edge of the canvas and the play area, in port pixels.</summary>
    private static int GetMargin()
    {
        return ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.PlayfieldMarginArcadePixels);
    }
}
