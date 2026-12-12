using Robotron2084.Entities.Extensions;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A player walking onto an electrode. Both the player and the electrode die, unless the player cannot be hurt
///     just now.
/// </summary>
internal sealed class PlayerVsElectrodeCollisionRule : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect(ICollisionScene collisionScene, FieldEntities fieldEntities)
    {
        foreach (var player in collisionScene.GetPlayersThatCanBeHurt().ToList())
        {
            var touched =
                fieldEntities.Electrodes.FirstOrDefault(electrode => electrode.IsAlive() && collisionScene.Touches(player, electrode));
            if (touched is not null) yield return new PlayerHitElectrodeResult(touched, player);
        }
    }
}
