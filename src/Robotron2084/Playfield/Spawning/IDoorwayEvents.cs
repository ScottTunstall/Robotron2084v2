using Robotron2084.Playfield.Walls;

namespace Robotron2084.Playfield.Spawning;

/// <summary>
///     Where a doorway spawn strategy announces that everything it was letting through a door has come through. The
///     playfield listens and decides what the door does next (port only, notes §157).
/// </summary>
public interface IDoorwayEvents
{
    /// <summary>Announces that nothing more is coming through a door.</summary>
    /// <param name="door">The door.</param>
    void RaiseDoorwayFinished(WallDoor door);
}
