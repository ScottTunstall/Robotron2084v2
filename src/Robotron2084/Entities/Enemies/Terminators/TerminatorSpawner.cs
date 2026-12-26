using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Terminators;

/// <summary>Puts the Terminators on the playfield at an open door. Port only (notes §175).</summary>
internal sealed class TerminatorSpawner
{
    private readonly PlayField _playField;
    private readonly TerminatorList _terminators;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="terminators">The Terminators on the playfield, which new ones are added to.</param>
    public TerminatorSpawner(PlayField playField, TerminatorList terminators)
    {
        _playField = playField;
        _terminators = terminators;
    }

    /// <summary>Brings a row of Terminators through a door, side by side across the opening.</summary>
    /// <param name="door">The open door.</param>
    /// <param name="count">How many are in the row.</param>
    public void Spawn(WallDoor door, int count)
    {
        for (var lane = 0; lane < count; lane++)
            _terminators.Add(new Terminator(_playField.EntityParams, GetPlace(door, lane, count), _playField.WaveParams.HulkBeatIntervalArcadeFrames));
    }

    /// <summary>Gets where a Terminator's top-left corner goes: just inside the wall, in its place across the opening.</summary>
    /// <param name="door">The door.</param>
    /// <param name="lane">Which place across the opening, counted from 0.</param>
    /// <param name="lanes">How many come through side by side, spread evenly across the opening.</param>
    private IntVector2 GetPlace(WallDoor door, int lane, int lanes)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TerminatorCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TerminatorCollisionSize.Height);
        var bounds = _playField.GetPlayfieldBounds();
        var laneCentre = door.GetStart() + (((2 * lane) + 1) * door.GapLength / (2 * lanes));

        return door.Side switch
        {
            WallDoorSide.North => new IntVector2(laneCentre - (width / 2), bounds.Y),
            WallDoorSide.South => new IntVector2(laneCentre - (width / 2), bounds.Bottom - height),
            WallDoorSide.West => new IntVector2(bounds.X, laneCentre - (height / 2)),
            WallDoorSide.East => new IntVector2(bounds.Right - width, laneCentre - (height / 2)),
            _ => throw new ArgumentOutOfRangeException(nameof(door), door.Side, "The door is not in a wall.")
        };
    }
}
