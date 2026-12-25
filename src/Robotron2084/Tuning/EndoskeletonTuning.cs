namespace Robotron2084.Tuning;

/// <summary>How the endoskeleton walks. Port only: the arcade has no endoskeleton.</summary>
public static class EndoskeletonTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     endoskeleton's walk frames shows for.
    /// </summary>
    public const int WalkAnimationIntervalArcadeFrames = 8;
}
