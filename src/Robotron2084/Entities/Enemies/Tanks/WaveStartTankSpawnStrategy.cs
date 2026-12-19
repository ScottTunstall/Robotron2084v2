using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Tanks;

/// <summary>
///     Puts back the tanks that were alive when the player last died, each at full size and not too near where the
///     player starts.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Original source: <c>RRTK4.ASM</c> <c>TNKSTV</c></item>
///         <item>Disassembly: <c>asm/robomame.asm</c>, the tank start routine</item>
///     </list>
///     The wave table never brings tanks: a quark drops them. They are here because a death keeps the robots that were
///     left (notes §134).
/// </remarks>
public sealed class WaveStartTankSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        for (var i = 0; i < playField.WaveParams.TankCount; i++)
        {
            var position =
                waveStartSpawnParams.SpawnPlacement.FindSpawnPointAwayFrom(waveStartSpawnParams.PlayerStart, SpawnTuning.GruntMinDistanceFromPlayer);
            var tank = new Tank(playField.EntityParams, position, playField.WaveParams.TankFireDelay, true);
            waveStartSpawnParams.PlayfieldEntities.Tanks.Add(tank);
        }
    }
}
