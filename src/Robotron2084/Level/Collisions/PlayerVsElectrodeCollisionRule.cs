using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A player walking onto an electrode. Both the player and the electrode die, unless the player cannot be hurt
///     just now.
/// </summary>
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="players">The players.</param>
/// <param name="electrodes">The electrodes.</param>
internal sealed class PlayerVsElectrodeCollisionRule(IContactTest contactTest, PlayerList players, ElectrodeList electrodes) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var player in players.GetPlayersThatCanBeHurt())
        {
            var touched = electrodes.FindFirstAlive(electrode => contactTest.Touches(player, electrode));
            if (touched is not null) yield return new PlayerHitElectrodeResult(touched, player);
        }
    }
}
