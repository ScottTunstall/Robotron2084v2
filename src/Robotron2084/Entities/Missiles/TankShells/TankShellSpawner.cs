using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;

namespace Robotron2084.Entities.Missiles.TankShells;

/// <summary>Puts the shells that tanks fire on the playfield.</summary>
/// <remarks>Whether a tank may fire another is the <see cref="TankShellLimit" />'s to say.</remarks>
internal sealed class TankShellSpawner
{
    private readonly PlayField _playField;
    private readonly TankShellList _tankShells;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="tankShells">The shells on the playfield, which new ones are added to.</param>
    public TankShellSpawner(PlayField playField, TankShellList tankShells)
    {
        _playField = playField;
        _tankShells = tankShells;
    }

    /// <summary>A tank fires a shell at, or at a wall near, the player.</summary>
    /// <param name="origin">The tank's top-left corner.</param>
    /// <remarks>
    ///     Original source: <c>RRTK4.ASM</c> <c>TNKFIR</c>, which asks for <c>TKFSND</c>. The wave's count of shells goes up
    ///     here, and only a laser hit brings it down (the fizzle bug, notes §53).
    /// </remarks>
    public void Spawn(IntVector2 origin)
    {
        _playField.TankShellLimit.CountShellFired();
        var tankShell = new TankShell(_playField.EntityParams, origin,
            new TankShellAimParams(_playField.PlayfieldPlayers.GetNearestPlayerPosition(origin), _playField.WaveParams.TankShellSpeed, _playField.GetPlayfieldBounds()));
        _tankShells.Add(tankShell);
        _playField.PlaySoundFrom(SoundTables.TankFire, tankShell.GetBounds());
    }
}
