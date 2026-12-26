namespace Robotron2084.Tuning;

/// <summary>How the Terminator walks. Port only: the arcade has no Terminator.</summary>
public static class TerminatorTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     Terminator's walk frames shows for.
    /// </summary>
    public const int WalkAnimationIntervalArcadeFrames = 8;
}
