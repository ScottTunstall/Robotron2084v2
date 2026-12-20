using Robotron2084.Core;

namespace Robotron2084.Tuning;

/// <summary>When the EvilOttos come on to the playfield, and how they chase the players. Port only: the arcade has no EvilOtto.</summary>
public static class EvilOttoTuning
{
    /// <summary>How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the EvilOtto's animation frames shows for.</summary>
    public const int AnimationIntervalArcadeFrames = 6;

    /// <summary>How long one of the EvilOtto's <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> lasts. It moves one step along its hop on each.</summary>
    public const int BeatIntervalArcadeFrames = 2;

    /// <summary>The most robots that can be alive on the playfield for the EvilOttos to come. The progs count; the hulks, which cannot be killed, do not.</summary>
    public const int MostRobotsLeftForRelease = 2;

    /// <summary>The shortest time, in <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>, from the last robot killed to the EvilOttos coming: 3 seconds.</summary>
    public const int MinReleaseDelayTicks = 3 * ArcadeClock.PortTicksPerSecond;

    /// <summary>The longest time, in <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>, from the last robot killed to the EvilOttos coming: 15 seconds.</summary>
    public const int MaxReleaseDelayTicks = 15 * ArcadeClock.PortTicksPerSecond;

    /// <summary>How high every hop goes, in rows (one arcade pixel each).</summary>
    public const int HopRows = 7;

    /// <summary>How many beats one hop takes, from leaving the ground to landing.</summary>
    public const int HopSteps = 24;

    /// <summary>How far one step along the ground goes, in port pixels, sideways and up or down alike.</summary>
    public const int StepPixels = 1;

    /// <summary>
    ///     How long an EvilOtto that has just come on waits between one step and the next, in
    ///     <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see>. It is the longest the wait ever is.
    /// </summary>
    public const int MaxStepIntervalClockUnits = 12;

    /// <summary>
    ///     The shortest the wait between steps can get, in <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see>.
    ///     Even then the EvilOtto is much slower than a player, who can always outrun it.
    /// </summary>
    public const int MinStepIntervalClockUnits = 6;

    /// <summary>How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> an EvilOtto is on the playfield between one speed-up and the next.</summary>
    public const int SpeedUpIntervalArcadeFrames = 225;

    /// <summary>How much each speed-up cuts the wait between steps by, in <see cref="Robotron2084.Core.ArcadeClock.ClockUnitsPerSecond">clock units</see>.</summary>
    public const int StepIntervalCutClockUnits = 1;
}
