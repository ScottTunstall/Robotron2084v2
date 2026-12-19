using Robotron2084.Entities.Models;
using Robotron2084.Playfield.Walls;

namespace Robotron2084.Playfield.Spawning;

/// <summary>The robots still to come through one open door, a row at a time. Port only (notes §157).</summary>
/// <param name="door">The door.</param>
/// <param name="robots">The robots that come through it, by kind, in the order they come.</param>
/// <param name="ticksBetweenRows">The ticks between one row and the next, and before the first.</param>
internal sealed class DoorwayBatch(WallDoor door, IReadOnlyList<EnemyKind> robots, int ticksBetweenRows)
{
    private readonly Queue<EnemyKind> _robots = new(robots);
    private readonly int _ticksBetweenRows = ticksBetweenRows;
    private int _ticksUntilNextRow = ticksBetweenRows;

    /// <summary>The door.</summary>
    public WallDoor Door { get; } = door;

    /// <summary>Counts the robots still to come through the door.</summary>
    public int CountRobotsToCome()
    {
        return _robots.Count;
    }

    /// <summary>Counts the robots of one kind still to come through the door.</summary>
    /// <param name="kind">The kind.</param>
    public int CountRobotsToCome(EnemyKind kind)
    {
        return _robots.Count(robot => robot == kind);
    }

    /// <summary>Counts down by one tick to the next row, while robots are still to come.</summary>
    public void Tick()
    {
        if (_robots.Count > 0)
            _ticksUntilNextRow--;
    }

    /// <summary>Records a row that has come through, and starts the wait for the next.</summary>
    /// <param name="robotsInRow">How many robots were in the row.</param>
    public void RecordRow(int robotsInRow)
    {
        for (var robot = 0; robot < robotsInRow; robot++)
            _robots.Dequeue();

        _ticksUntilNextRow = _ticksBetweenRows;
    }

    /// <summary>Gets the robots in the next row, by kind: the next ones to come.</summary>
    /// <param name="mostInRow">The most robots in a row.</param>
    public IReadOnlyList<EnemyKind> GetNextRow(int mostInRow)
    {
        return [.. _robots.Take(mostInRow)];
    }

    /// <summary>Says whether every robot has come through.</summary>
    public bool HasLetAllThrough()
    {
        return _robots.Count == 0;
    }

    /// <summary>Says whether a row comes through now.</summary>
    public bool IsRowDue()
    {
        return _robots.Count > 0 && _ticksUntilNextRow <= 0;
    }
}
