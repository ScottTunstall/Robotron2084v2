namespace Robotron2084.Tuning;

/// <summary>How the hunter killer looks, moves, fires and is destroyed. Port only: the arcade has no hunter killer.</summary>
public static class HunterKillerTuning
{
    /// <summary>
    ///     How many port pixels it comes down on each move while it comes in through the top wall. It is slow enough for a
    ///     player below to get out of its way.
    /// </summary>
    public const int ComeInPixelsPerMove = 1;

    /// <summary>How wide its door in the top wall opens, in arcade pixels. It is wider than the hunter killer.</summary>
    public const int DoorGapArcadePixels = 52;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeClock.ArcadeFramesPerSecond">fiftieths of a second</see> each
    ///     animation frame of an engine's flame shows for.
    /// </summary>
    public const int FlameAnimationIntervalArcadeFrames = 3;

    /// <summary>How many lasers it takes to destroy a hunter killer.</summary>
    public const int HitsToDestroy = 20;

    /// <summary>How many squares, each as big as the laser's tip, a laser is drawn as.</summary>
    public const int LaserLengthSegments = 9;

    /// <summary>How many of those squares cover the distance a laser flies in one move.</summary>
    public const int LaserSegmentsPerMove = 3;

    /// <summary>
    ///     How far a laser flies on each move, in port pixels, at any angle. It is half as fast as the player's own laser, so
    ///     that it can be dodged.
    /// </summary>
    public const int LaserSpeedPixels = PlayerTuning.LaserSpeed / 2;

    /// <summary>How wide and tall a laser's tip is, in arcade pixels.</summary>
    public const int LaserTipArcadePixels = 2;

    /// <summary>The most <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> it waits between shots. Each wait is picked at random.</summary>
    public const int MaxTicksBetweenShots = 80;

    /// <summary>The fewest <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> it waits between shots.</summary>
    public const int MinTicksBetweenShots = 30;

    /// <summary>How many seconds after a Terminator wave starts the hunter killer comes in.</summary>
    public const int SecondsToArrival = 30;
}
