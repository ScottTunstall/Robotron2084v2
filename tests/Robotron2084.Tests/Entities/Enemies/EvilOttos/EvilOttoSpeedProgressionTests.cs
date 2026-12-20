using Robotron2084.Core;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.EvilOttos;

/// <summary>An EvilOtto gets a little faster the longer it has been on the playfield (port only; notes §167).</summary>
public sealed class EvilOttoSpeedProgressionTests
{
    private const int TicksPerSpeedUp = EvilOttoTuning.SpeedUpIntervalArcadeFrames * ArcadeClock.PortTicksPerSecond / ArcadeClock.ArcadeFramesPerSecond;

    [Fact]
    public void TheWaitBetweenStepsIsCutALittleAtATime_AndOnlyWhenASpeedUpIsDue()
    {
        var evilOttoSpeedProgression = new EvilOttoSpeedProgression();

        Update(evilOttoSpeedProgression, TicksPerSpeedUp - 1);
        Assert.Equal(EvilOttoTuning.MaxStepIntervalClockUnits, evilOttoSpeedProgression.StepIntervalClockUnits);

        Update(evilOttoSpeedProgression, 1);
        Assert.Equal(EvilOttoTuning.MaxStepIntervalClockUnits - EvilOttoTuning.StepIntervalCutClockUnits, evilOttoSpeedProgression.StepIntervalClockUnits);
    }

    [Fact]
    public void TheWaitNeverGetsShorterThanTheShortest()
    {
        var evilOttoSpeedProgression = new EvilOttoSpeedProgression();

        Update(evilOttoSpeedProgression, TicksPerSpeedUp * EvilOttoTuning.MaxStepIntervalClockUnits * 2);

        Assert.Equal(EvilOttoTuning.MinStepIntervalClockUnits, evilOttoSpeedProgression.StepIntervalClockUnits);
    }

    private static void Update(EvilOttoSpeedProgression evilOttoSpeedProgression, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
            evilOttoSpeedProgression.Update();
    }
}
