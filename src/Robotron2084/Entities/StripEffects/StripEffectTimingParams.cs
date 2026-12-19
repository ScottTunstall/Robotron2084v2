namespace Robotron2084.Entities.StripEffects;

/// <summary>When a <see cref="StripEffect" /> takes its first step, and how it ends.</summary>
public sealed record StripEffectTimingParams
{
    /// <summary>Makes the description of an effect's timing.</summary>
    /// <param name="startClockUnits">
    ///     How far into the wait for its first step the effect starts, in <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see>.
    ///     It is below zero when the effect has to wait longer than usual for its first step.
    /// </param>
    /// <param name="isClosedUpAtTheEnd">True for an appear that is drawn with its strips fully closed up before it ends.</param>
    public StripEffectTimingParams(int startClockUnits = 0, bool isClosedUpAtTheEnd = false)
    {
        StartClockUnits = startClockUnits;
        IsClosedUpAtTheEnd = isClosedUpAtTheEnd;
    }

    /// <summary>True for an appear that is drawn with its strips fully closed up before it ends.</summary>
    public bool IsClosedUpAtTheEnd { get; }

    /// <summary>How far into the wait for its first step the effect starts, in clock units.</summary>
    public int StartClockUnits { get; }
}
