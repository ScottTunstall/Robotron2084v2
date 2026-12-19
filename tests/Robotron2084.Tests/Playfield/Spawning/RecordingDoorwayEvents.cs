using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Walls;

namespace Robotron2084.Tests.Playfield.Spawning;

/// <summary>Keeps every door whose doorway is announced as finished, in order.</summary>
internal sealed class RecordingDoorwayEvents : IDoorwayEvents
{
    /// <summary>The doors that have let everything through, first first.</summary>
    public List<WallDoor> FinishedDoors { get; } = [];

    /// <inheritdoc />
    public void RaiseDoorwayFinished(WallDoor door)
    {
        FinishedDoors.Add(door);
    }
}
