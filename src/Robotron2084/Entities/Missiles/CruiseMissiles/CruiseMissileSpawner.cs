using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Missiles.CruiseMissiles;

/// <summary>Puts the cruise missiles that brains fire on the playfield, and says whether there is room for another.</summary>
internal sealed class CruiseMissileSpawner
{
    private readonly PlayField _playField;
    private readonly CruiseMissileList _cruiseMissiles;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="cruiseMissiles">The cruise missiles on the playfield, which new ones are added to.</param>
    public CruiseMissileSpawner(PlayField playField, CruiseMissileList cruiseMissiles)
    {
        _playField = playField;
        _cruiseMissiles = cruiseMissiles;
    }

    /// <summary>Says whether a brain may fire another cruise missile.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, <c>BCMCNT</c>.</remarks>
    public bool CanSpawn()
    {
        return _cruiseMissiles.CountOnPlayfield() < CruiseMissileTuning.Max;
    }

    /// <summary>A brain fires a cruise missile at the player.</summary>
    /// <param name="origin">Where the missile starts.</param>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, which asks for <c>BSHSND</c>.</remarks>
    public void Spawn(IntVector2 origin)
    {
        var cruiseMissile = new CruiseMissile(_playField.EntityParams, origin, _playField.PlayfieldPlayers.GetNearestPlayerPosition(origin));
        _cruiseMissiles.Add(cruiseMissile);
        _playField.PlaySoundFrom(SoundTables.BrainShoot, cruiseMissile.GetBounds());
    }
}
