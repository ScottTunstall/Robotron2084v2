using Robotron2084.Playfield.Walls;

namespace Robotron2084.Tests.Playfield.Walls;

/// <summary>Keeps every door that announces it has opened, in order.</summary>
internal sealed class RecordingWallDoorEvents : IWallDoorEvents
{
    /// <summary>The doors that have announced they are open, first first.</summary>
    public List<WallDoor> OpenedDoors { get; } = [];

    /// <inheritdoc />
    public void RaiseDoorOpened(WallDoor door)
    {
        OpenedDoors.Add(door);
    }
}
