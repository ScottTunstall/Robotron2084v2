using System.Collections.Immutable;

namespace Robotron2084.Tuning;

/// <summary>How the Terminator walks, how tough it is, and when the Terminators come in. Port only: the arcade has no Terminator.</summary>
public static class TerminatorTuning
{
    /// <summary>The most doors a group of Terminators comes in through.</summary>
    public const int DoorsPerGroup = 2;

    /// <summary>How many lasers it takes to destroy a Terminator.</summary>
    public const int HitsToDestroy = 6;

    /// <summary>How many Terminators come through a door side by side.</summary>
    public const int TerminatorsPerRow = 2;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> pass between one row of Terminators
    ///     coming through a door and the next. It gives a row time to step out of the way.
    /// </summary>
    public const int TicksBetweenRows = 60;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each of the
    ///     Terminator's walk frames shows for.
    /// </summary>
    public const int WalkAnimationIntervalArcadeFrames = 16;

    /// <summary>How many Terminators come in together, group by group. Each group is bigger than the one before.</summary>
    public static readonly ImmutableArray<int> GroupSizes = [2, 3, 4, 5, 6, 7, 8];

    /// <summary>
    ///     How many seconds pass between one group and the next. Each wait is the two before it added together, so it is the
    ///     Fibonacci numbers doubled. The first group comes in as soon as the wave starts, so there is one wait fewer than there
    ///     are groups.
    /// </summary>
    public static readonly ImmutableArray<int> SecondsBetweenGroups = [2, 4, 6, 10, 16, 26];
}
