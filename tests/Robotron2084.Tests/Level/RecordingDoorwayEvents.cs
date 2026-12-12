using Robotron2084.Level;
using Robotron2084.Level.Spawning;

namespace Robotron2084.Tests.Level;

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
