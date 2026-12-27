namespace Robotron2084.Entities.Enemies.Brains;

/// <summary>What a wave sets for its brains: how long it is from one beat to the next, and how often they fire a cruise missile.</summary>
public sealed record BrainWaveParams
{
    /// <summary>Makes the settings of one wave's brains.</summary>
    /// <param name="beatIntervalArcadeFrames">
    ///     How long it is from one of a brain's <see cref="Core.ArcadeFrameTimer">beats</see> to the next, on this wave. A bigger
    ///     number makes a slower brain.
    /// </param>
    /// <param name="fireIntervalBeats">The longest this wave's brains wait between cruise missiles, in <see cref="Core.ArcadeFrameTimer">beats</see>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either is below 0.</exception>
    public BrainWaveParams(int beatIntervalArcadeFrames, int fireIntervalBeats)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(beatIntervalArcadeFrames);
        ArgumentOutOfRangeException.ThrowIfNegative(fireIntervalBeats);

        BeatIntervalArcadeFrames = beatIntervalArcadeFrames;
        FireIntervalBeats = fireIntervalBeats;
    }

    /// <summary>How long it is from one of a brain's beats to the next, on this wave, in arcade frames.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNSLP</c>, the sleep of <c>BRNSPD</c> frames at the end of each beat.</item>
    ///         <item>Disassembly: <c>BRAIN_AI</c> (<c>$1BEE</c>), the wait loaded from <c>$BE63</c> at <c>$1C9C</c>.</item>
    ///         <item>
    ///             The beat itself takes no extra frame. The task loop (<c>$D1DA</c>) takes 1 off the wait each frame, and
    ///             runs the beat on the frame the wait reaches 0.
    ///         </item>
    ///     </list>
    /// </remarks>
    public int BeatIntervalArcadeFrames { get; }

    /// <summary>The longest this wave's brains wait between cruise missiles, in beats.</summary>
    public int FireIntervalBeats { get; }
}
