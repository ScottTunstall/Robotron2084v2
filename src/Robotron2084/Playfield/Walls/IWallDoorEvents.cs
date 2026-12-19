namespace Robotron2084.Playfield.Walls;

/// <summary>
///     Where a door in the playfield's wall announces that it has opened. The playfield listens and decides what comes
///     through (port only, notes §157).
/// </summary>
public interface IWallDoorEvents
{
    /// <summary>Announces that a door has slid wide open. It stays open until it is told to shut.</summary>
    /// <param name="door">The door that has opened.</param>
    void RaiseDoorOpened(WallDoor door);
}
