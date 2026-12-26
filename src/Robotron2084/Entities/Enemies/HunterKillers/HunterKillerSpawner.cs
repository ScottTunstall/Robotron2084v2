using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;

namespace Robotron2084.Entities.Enemies.HunterKillers;

/// <summary>Puts a hunter killer above the top wall, ready to come down through its door. Port only (notes §175).</summary>
internal sealed class HunterKillerSpawner
{
    private readonly HunterKillerList _hunterKillers;
    private readonly PlayField _playField;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="hunterKillers">The hunter killers on the playfield, which a new one is added to.</param>
    public HunterKillerSpawner(PlayField playField, HunterKillerList hunterKillers)
    {
        _playField = playField;
        _hunterKillers = hunterKillers;
    }

    /// <summary>Brings a hunter killer in through the open door in the top wall.</summary>
    /// <param name="door">The open door.</param>
    /// <returns>The hunter killer, which is still above the wall.</returns>
    public HunterKiller Spawn(WallDoor door)
    {
        var hunterKiller = new HunterKiller(_playField.EntityParams, new IntVector2(door.Centre, _playField.GetPlayfieldBounds().Y));
        _hunterKillers.Add(hunterKiller);
        return hunterKiller;
    }
}
