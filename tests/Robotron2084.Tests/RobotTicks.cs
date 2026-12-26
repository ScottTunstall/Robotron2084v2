using Microsoft.Xna.Framework;
using Robotron2084.Playfield;

namespace Robotron2084.Tests;

/// <summary>
///     Runs a playfield by the ticks the robots take, for tests that count the arcade's own passes. The robots miss some
///     ticks when there is a lot on the playfield (<see cref="ArcadeSlowdown" />).
/// </summary>
internal static class RobotTicks
{
    /// <summary>Runs the playfield until the robots have taken one more tick.</summary>
    /// <param name="playField">The playfield.</param>
    public static void TakeOne(PlayField playField)
    {
        do
        {
            playField.Update(new GameTime());
        } while (playField.IsRobotsTickMissed);
    }
}
