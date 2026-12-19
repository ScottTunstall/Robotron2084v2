using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Tanks;

/// <summary>Puts the tanks that quarks drop on the playfield, and says whether there is room for another.</summary>
internal sealed class TankSpawner
{
    private readonly PlayField _playField;
    private readonly TankList _tanks;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="tanks">The tanks on the playfield, which new ones are added to.</param>
    public TankSpawner(PlayField playField, TankList tanks)
    {
        _playField = playField;
        _tanks = tanks;
    }

    /// <summary>Says whether a quark may drop another tank: there may be twenty at most.</summary>
    /// <remarks>Original source: <c>TNKCNT</c> (notes §11).</remarks>
    public bool CanSpawn()
    {
        return _tanks.CountOnPlayfield() < SpawnTuning.MaxTanks;
    }

    /// <summary>A quark drops a tank. The tank is kept inside the playfield, because the quark can be against a wall.</summary>
    /// <param name="position">Where the quark is.</param>
    /// <returns>The new tank.</returns>
    /// <remarks>Original source: <c>RRTK4.ASM</c>, which asks for <c>TKDSND</c>.</remarks>
    public Tank Spawn(IntVector2 position)
    {
        Tank tank = new(_playField.EntityParams, Tank.GetPositionInside(_playField.GetPlayfieldBounds(), position),
            _playField.WaveParams.TankFireDelay, false);
        _tanks.Add(tank);
        _playField.PlaySoundFrom(SoundTables.TankDrop, tank.GetBounds());
        return tank;
    }
}
