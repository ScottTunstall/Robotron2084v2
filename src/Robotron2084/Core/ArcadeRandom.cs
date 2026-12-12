namespace Robotron2084.Core;

/// <summary>The arcade's way of picking a number up to a limit, which is not an even spread.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRF.ASM</c>, the routine that gets a random number lower than or equal to a limit.</item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> <c>$D6B6</c>. It takes a random byte, and halves it until it is no
///             bigger than the
///             limit. A result of 0 becomes 1.
///         </item>
///     </list>
///     Halving makes the small numbers come up more often than the large ones, so this is not the same as picking evenly
///     from 1 to the limit. Enforcers' fire delays use it (notes §145).
/// </remarks>
public static class ArcadeRandom
{
    /// <summary>The sides of the random byte the arcade starts from.</summary>
    private const int MaxValue = 256;

    /// <summary>Picks a number from 1 up to <paramref name="limit" />, the way the arcade does.</summary>
    /// <param name="random">Where the random byte comes from.</param>
    /// <param name="limit">
    ///     The biggest number that can be picked. A limit of 0 gives 1, as in the arcade, and a limit above 255 is as good as 255,
    ///     because the byte it starts from is never bigger.
    /// </param>
    /// <returns>A number from 1 up to the limit.</returns>
    /// <exception cref="ArgumentNullException">The random source is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The limit is below 0, which would never stop halving.</exception>
    public static int PickUpTo(Random random, int limit)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegative(limit);

        var value = random.Next(MaxValue);
        while (value > limit)
            value >>= 1;

        return value == 0 ? 1 : value;
    }
}
