namespace Robotron2084.Tuning;

/// <summary>
///     When the robots a two-player simultaneous wave holds back are let in through the doors in the walls, and how they
///     come through. Port only: the arcade has no doors (notes §157).
/// </summary>
public static class DoorwayTuning
{
    /// <summary>The most enemies left alive at which robots held back are let in. Each time, the number is picked at random from the fewest to the most.</summary>
    public const int MostEnemiesLeftForRelease = 10;

    /// <summary>The fewest enemies left alive at which robots held back are let in (<see cref="MostEnemiesLeftForRelease" />).</summary>
    public const int FewestEnemiesLeftForRelease = 5;

    /// <summary>The most robots that come through one door each time it opens, a row after another.</summary>
    public const int RobotsPerDoor = 12;

    /// <summary>The most robots in one row coming through a door. A row is spread across the opening, and its robots may overlap.</summary>
    public const int RobotsPerRow = 3;

    /// <summary>How many <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see> pass between one row of robots coming through a door and the next.</summary>
    public const int TicksBetweenRows = 12;
}
