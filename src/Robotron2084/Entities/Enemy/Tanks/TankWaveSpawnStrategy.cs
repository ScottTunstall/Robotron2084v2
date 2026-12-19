using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemy.Tanks;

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
public sealed class TankWaveSpawnStrategy : IWaveSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveSpawnParams waveSpawnParams)
    {
        var playField = waveSpawnParams.PlayField;
        for (var i = 0; i < playField.WaveParams.TankCount; i++)
        {
            var position =
                waveSpawnParams.SpawnPlacement.FindSpawnPointAwayFrom(waveSpawnParams.PlayerStart, SpawnTuning.GruntMinDistanceFromPlayer);
            var tank = new Tank(playField.EntityParams, position, playField.WaveParams.TankFireDelay, true);
            waveSpawnParams.PlayfieldEntities.Tanks.Add(tank);
        }
    }
}
