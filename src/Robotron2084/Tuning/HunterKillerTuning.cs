namespace Robotron2084.Tuning;

/// <summary>How the hunter killer looks as it hovers. Port only: the arcade has no hunter killer.</summary>
public static class HunterKillerTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each
    ///     animation frame of an engine's flame shows for.
    /// </summary>
    public const int FlameAnimationIntervalArcadeFrames = 3;
}
