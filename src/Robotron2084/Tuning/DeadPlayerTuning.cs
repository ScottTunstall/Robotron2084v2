namespace Robotron2084.Tuning;

/// <summary>How a dead player's flies go round. The dead player is port only, so none of this comes from the arcade.</summary>
public static class DeadPlayerTuning
{
    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     dead player's frames shows for: how long the flies take to go one step round their ring.
    /// </summary>
    public const int FliesStepIntervalArcadeFrames = 4;
}
