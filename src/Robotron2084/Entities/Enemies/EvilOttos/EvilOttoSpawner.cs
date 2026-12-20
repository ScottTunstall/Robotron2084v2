using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Players;
using Robotron2084.Events.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.EvilOttos;

/// <summary>Puts the EvilOttos on the playfield at an open door, one for each player. Port only (notes §167).</summary>
internal sealed class EvilOttoSpawner
{
    private readonly EvilOttoList _evilOttos;
    private readonly PlayField _playField;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="evilOttos">The EvilOttos on the playfield, which new ones are added to.</param>
    public EvilOttoSpawner(PlayField playField, EvilOttoList evilOttos)
    {
        _playField = playField;
        _evilOttos = evilOttos;
    }

    /// <summary>Gets the living players no EvilOtto is chasing.</summary>
    public PlayerList GetPlayersNotChased()
    {
        return [.. _playField.Players.GetAlivePlayers().Where(player => !_evilOttos.IsAnyChasing(player))];
    }

    /// <summary>
    ///     Brings an EvilOtto through a door for each living player none is chasing, side by side across the opening, and
    ///     announces once that they have arrived (<see cref="GameEventKind.EvilOttosArrived" />).
    /// </summary>
    /// <param name="door">The open door.</param>
    public void Spawn(WallDoor door)
    {
        var playersNotChased = GetPlayersNotChased();
        if (playersNotChased.Count == 0)
            return;

        for (var lane = 0; lane < playersNotChased.Count; lane++)
            _evilOttos.Add(new EvilOtto(_playField.EntityParams, GetPlace(door, lane, playersNotChased.Count), playersNotChased[lane]));

        _playField.GameEvents.Raise(new GameEvent(GameEventKind.EvilOttosArrived, _evilOttos[^1].Position));
    }

    /// <summary>Gets where an EvilOtto's top-left corner goes: just inside the wall, in its place across the opening.</summary>
    /// <param name="door">The door.</param>
    /// <param name="lane">Which place across the opening, counted from 0.</param>
    /// <param name="lanes">How many EvilOttos come through, spread evenly across the opening.</param>
    private IntVector2 GetPlace(WallDoor door, int lane, int lanes)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EvilOttoCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EvilOttoCollisionSize.Height);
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
