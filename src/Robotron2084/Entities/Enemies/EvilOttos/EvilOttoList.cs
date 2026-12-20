using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;

namespace Robotron2084.Entities.Enemies.EvilOttos;

/// <summary>The EvilOttos on the field. Port only: the arcade has no such robot.</summary>
public sealed class EvilOttoList : EntityList<EvilOtto>
{
    /// <summary>Finds the enemies the living EvilOttos are touching that die of it, EvilOtto by EvilOtto.</summary>
    /// <param name="playfieldEntities">The lists of enemies, one for each kind.</param>
    /// <returns>One result for each enemy touched, found one at a time.</returns>
    internal IEnumerable<EvilOttoTouchedEnemyResult> GetEnemiesTouched(PlayfieldEntities playfieldEntities)
    {
        foreach (var evilOtto in this)
            foreach (var touch in evilOtto.GetEnemiesTouched(playfieldEntities))
                yield return touch;
    }

    /// <summary>Says whether an EvilOtto is chasing a player.</summary>
    /// <param name="player">The player.</param>
    public bool IsAnyChasing(Player player)
    {
        return FindFirstAlive(evilOtto => evilOtto.TargetPlayer == player) is not null;
    }
}
