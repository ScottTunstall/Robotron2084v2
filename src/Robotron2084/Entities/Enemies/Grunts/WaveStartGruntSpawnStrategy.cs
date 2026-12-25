using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Grunts;

/// <summary>
///     Puts the wave's grunts on the field, outside the <see cref="PlayerClearArea" /> and clear of everything put down before
///     them, each other included.
/// </summary>
/// <remarks>
///     Each grunt gets the wave's stagger limit, which shrinks as grunts die (notes §29).
///     Disassembly: <c>INITIALISE_ALL_GRUNTS</c> (<c>$38AA</c>).
/// </remarks>
public sealed class WaveStartGruntSpawnStrategy : IWaveStartSpawnStrategy
{
    /// <inheritdoc />
    public void Spawn(WaveStartSpawnParams waveStartSpawnParams)
    {
        var playField = waveStartSpawnParams.PlayField;
        var playfieldEntities = waveStartSpawnParams.PlayfieldEntities;
        var placement = waveStartSpawnParams.SpawnPlacement;
        var playerClearArea = PlayerClearArea.GetForWave(playField.WaveParams.WaveNumber);
        for (var i = 0; i < playField.WaveParams.GruntCount; i++)
        {
            var position = placement.FindPosition(CollisionSizes.GruntCollisionSize, playerClearArea, playfieldEntities.IsClearAtWaveStart);
            var grunt = new Grunt(playField.EntityParams, position, playField.WaveParams.GruntMoveDelay);
            playfieldEntities.Grunts.Add(grunt);
        }
    }
}
