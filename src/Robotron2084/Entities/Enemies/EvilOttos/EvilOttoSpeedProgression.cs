using Robotron2084.Core;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.EvilOttos;

/// <summary>Makes one EvilOtto a little faster the longer it has been on the playfield, down to a shortest wait between steps. Port only (notes §167).</summary>
/// <remarks>
///     Every <see cref="EvilOttoTuning.SpeedUpIntervalArcadeFrames" /> the wait between one step and the next is cut by
///     <see cref="EvilOttoTuning.StepIntervalCutClockUnits" />, until it is <see cref="EvilOttoTuning.MinStepIntervalClockUnits" />. Nothing
///     the players or the other robots do changes it.
/// </remarks>
internal sealed class EvilOttoSpeedProgression
{
    private readonly ArcadeFrameTimer _speedUpArcadeFrameTimer = new();

    /// <summary>How long the EvilOtto waits between one step and the next, in <see cref="ArcadeClock.ClockUnitsPerSecond">clock units</see>. A smaller number is a faster EvilOtto.</summary>
    public int StepIntervalClockUnits { get; private set; } = EvilOttoTuning.MaxStepIntervalClockUnits;

    /// <summary>Counts one <see cref="ArcadeClock.PortTicksPerSecond">tick</see> on the playfield, and cuts the wait between steps when it is time to.</summary>
    public void Update()
    {
        if (_speedUpArcadeFrameTimer.Tick(EvilOttoTuning.SpeedUpIntervalArcadeFrames))
            StepIntervalClockUnits = Math.Max(EvilOttoTuning.MinStepIntervalClockUnits, StepIntervalClockUnits - EvilOttoTuning.StepIntervalCutClockUnits);
    }
}
