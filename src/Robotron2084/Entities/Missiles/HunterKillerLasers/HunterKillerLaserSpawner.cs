using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;

namespace Robotron2084.Entities.Missiles.HunterKillerLasers;

/// <summary>Puts the lasers that hunter killers fire on the playfield. Port only.</summary>
internal sealed class HunterKillerLaserSpawner
{
    private readonly HunterKillerLaserList _hunterKillerLasers;
    private readonly PlayField _playField;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="hunterKillerLasers">The lasers on the playfield, which new ones are added to.</param>
    public HunterKillerLaserSpawner(PlayField playField, HunterKillerLaserList hunterKillerLasers)
    {
        _playField = playField;
        _hunterKillerLasers = hunterKillerLasers;
    }

    /// <summary>A hunter killer fires a laser.</summary>
    /// <param name="muzzle">Where the laser starts.</param>
    /// <param name="aim">The place it is fired at.</param>
    public void Spawn(IntVector2 muzzle, IntVector2 aim)
    {
        var laser = new HunterKillerLaser(_playField.EntityParams, muzzle, aim);
        _hunterKillerLasers.Add(laser);
        _playField.PlaySoundFrom(SoundTables.TankFire, laser.GetBounds());
    }
}
