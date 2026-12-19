using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Enforcers;

/// <summary>Puts the enforcers that spheroids drop on the playfield, and says whether there is room for another.</summary>
internal sealed class EnforcerSpawner
{
    private readonly PlayField _playField;
    private readonly EnforcerList _enforcers;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="enforcers">The enforcers on the playfield, which new ones are added to.</param>
    public EnforcerSpawner(PlayField playField, EnforcerList enforcers)
    {
        _playField = playField;
        _enforcers = enforcers;
    }

    /// <summary>Says whether a spheroid may drop another enforcer: there may be eight at most.</summary>
    /// <remarks>Original source: <c>ENFCNT</c> (notes §11).</remarks>
    public bool CanSpawn()
    {
        return _enforcers.CountOnPlayfield() < SpawnTuning.MaxEnforcers;
    }

    /// <summary>A spheroid drops an enforcer.</summary>
    /// <param name="position">Where the enforcer grows.</param>
    /// <remarks>Original source: <c>RRC11.ASM</c>, which asks for <c>ENDSND</c>.</remarks>
    public void Spawn(IntVector2 position)
    {
        var enforcer = new Enforcer(_playField.EntityParams, position, _playField.WaveParams.EnforcerFireDelay);
        _enforcers.Add(enforcer);
        _playField.PlaySoundFrom(SoundTables.EnforcerDropOff, enforcer.GetBounds());
    }
}
