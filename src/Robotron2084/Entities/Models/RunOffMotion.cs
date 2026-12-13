using Robotron2084.Core.Extensions;
using Robotron2084.Core.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Models;

/// <summary>
///     How a runner (<see cref="IRunsOff" />) runs off the screen: the step it takes on each
///     <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, and when its walk moves on.
/// </summary>
public sealed class RunOffMotion
{
    private int _ticksSinceFrameChange;

    /// <summary>Makes the motion for running one way.</summary>
    /// <param name="way">The way to run.</param>
    public RunOffMotion(Direction8 way)
    {
        Way = way;
        var unit = way.ToIntVector();
        Step = new IntVector2(unit.X * LastLifeLostTuning.RunOffStepXPixels, unit.Y * LastLifeLostTuning.RunOffStepYPixels);
    }

    /// <summary>How far the runner goes on each <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>, in port pixels.</summary>
    public IntVector2 Step { get; }

    /// <summary>The way the runner runs.</summary>
    public Direction8 Way { get; }

    /// <summary>
    ///     Counts one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see> and says whether the runner's
    ///     walk moves on to its next frame on it: every <see cref="LastLifeLostTuning.RunOffAnimationIntervalTicks" />
    ///     ticks.
    /// </summary>
    public bool IsNextFrameDue()
    {
        _ticksSinceFrameChange++;
        if (_ticksSinceFrameChange < LastLifeLostTuning.RunOffAnimationIntervalTicks)
            return false;

        _ticksSinceFrameChange = 0;
        return true;
    }
}
