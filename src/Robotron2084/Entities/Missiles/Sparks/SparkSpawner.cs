using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Missiles.Sparks;

/// <summary>Puts the sparks that enforcers fire on the playfield, and says whether there is room for another.</summary>
internal sealed class SparkSpawner
{
    private readonly PlayField _playField;
    private readonly SparkList _sparks;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="sparks">The sparks on the playfield, which new ones are added to.</param>
    public SparkSpawner(PlayField playField, SparkList sparks)
    {
        _playField = playField;
        _sparks = sparks;
    }

    /// <summary>Says whether an enforcer may fire another spark: there is a limit on how many may be in flight at once.</summary>
    public bool CanSpawn()
    {
        return _sparks.CountAlive() < SparkTuning.MaxActiveSparks;
    }

    /// <summary>An enforcer fires a spark at the player.</summary>
    /// <param name="origin">Where the spark starts.</param>
    /// <param name="playerPosition">Where the player is, which the spark is aimed at.</param>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>ENFSHT</c>, which asks for <c>ENFSND</c>. The wall's edges are passed on for
    ///     its rule that there is no sideways wobble when the player is near the left wall.
    /// </remarks>
    public void Spawn(IntVector2 origin, IntVector2 playerPosition)
    {
        var spark = new Spark(_playField.EntityParams, origin, playerPosition, _playField.GetPlayfieldBounds());
        _sparks.Add(spark);
        _playField.PlaySoundFrom(SoundTables.EnforcerShoot, spark.GetBounds());
    }
}
