namespace Robotron2084.Tuning;

/// <summary>
///     What happens when the last life of an EXTENDED game played one player at a time is lost: how long the dead player lies there before
///     the field clears, and how fast the robots and the family run off the screen. Port only, so none of this comes from
///     the arcade.
/// </summary>
public static class LastLifeLostTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> each step of a runner's walk
    ///     shows for while it runs off. It is quicker than any of their walks in the game.
    /// </summary>
    public const int RunOffAnimationIntervalTicks = 2;

    /// <summary>How many times faster than the player the robots and the family run off the screen.</summary>
    public const int RunOffSpeedTimesPlayers = 10;

    /// <summary>
    ///     How far a runner goes on each <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, in port pixels,
    ///     sideways and up or down alike: ten times the player's speed, to the nearest whole pixel.
    /// </summary>
    public const int RunOffStepPixels =
        ((PlayerTuning.PlayerPixelsPerSecond * RunOffSpeedTimesPlayers) + (Robotron2084.Core.ArcadeClock.PortTicksPerSecond / 2)) /
        Robotron2084.Core.ArcadeClock.PortTicksPerSecond;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> the robots and the family
    ///     stand still, looking at the dead player, before they run off: two seconds.
    /// </summary>
    public const int WaitBeforeRunningOffTicks = 2 * Robotron2084.Core.ArcadeClock.PortTicksPerSecond;
}
