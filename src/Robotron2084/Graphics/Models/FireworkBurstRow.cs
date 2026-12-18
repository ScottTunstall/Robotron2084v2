namespace Robotron2084.Graphics.Models;

/// <summary>One size of firework burst: how many sparks it throws, how fast, and for how long they last. Port only.</summary>
/// <param name="RingSparkCount">
///     How many sparks fly out at the burst's speed, spread evenly round the circle: the ring that spreads outwards.
/// </param>
/// <param name="CoreSparkCount">
///     How many slower sparks fly out in random directions, filling the middle of the burst as the ring spreads.
/// </param>
/// <param name="SparkSpeed">How fast each ring spark starts out, in 256ths of an arcade pixel a tick.</param>
/// <param name="SparkLifeTicks">How many port ticks each spark lasts.</param>
public readonly record struct FireworkBurstRow(int RingSparkCount, int CoreSparkCount, int SparkSpeed, int SparkLifeTicks)
{
    /// <summary>How many sparks the burst throws in all: its ring and its core.</summary>
    public int SparkCount => RingSparkCount + CoreSparkCount;
}
