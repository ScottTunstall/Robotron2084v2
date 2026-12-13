namespace Robotron2084.Tuning;

/// <summary>How the stretcher that carries off a dead player animates. The stretcher is port only, so none of this comes from the arcade.</summary>
public static class StretcherTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     stretcher's two walk frames shows for.
    /// </summary>
    public const int AnimationIntervalArcadeFrames = 8;
}
