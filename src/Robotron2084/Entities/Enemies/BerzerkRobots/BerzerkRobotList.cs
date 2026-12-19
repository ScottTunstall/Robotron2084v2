using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;

namespace Robotron2084.Entities.Enemies.BerzerkRobots;

/// <summary>The author's Berzerk robots on the field. Port only: the arcade has no such robot.</summary>
public sealed class BerzerkRobotList : EntityList<BerzerkRobot>
{
    /// <summary>Finds the electrodes the living BerzerkRobots are walking onto, robot by robot.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>One result for each robot that touches an electrode, found one at a time.</returns>
    internal IEnumerable<BerzerkRobotHitElectrodeResult> GetElectrodeHits(ElectrodeList electrodes)
    {
        foreach (var berzerkRobot in this)
            if (berzerkRobot.GetElectrodeHit(electrodes) is { } hit)
                yield return hit;
    }
}
