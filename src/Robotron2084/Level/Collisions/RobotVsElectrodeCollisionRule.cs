using Robotron2084.Entities;

using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Collections;
using Robotron2084.Level.Collisions.Models;

namespace Robotron2084.Level.Collisions;

/// <summary>
///     A grunt, a hulk or a BerzerkRobot (port only) walking onto an electrode. The robot and the electrode both die; a hulk
///     destroys the electrode and walks on.
/// </summary>
/// <remarks>
///     Original source, for the grunt and the hulk: <c>RRP8.ASM</c> <c>PSTKIL</c>. The BerzerkRobot's meeting is the grunt's, by the port's choice. The electrode shrivels and never bursts, and every grunt that
///     dies speeds up the grunts that are left.
/// </remarks>
/// <param name="contactTest">Says whether two things touch.</param>
/// <param name="grunts">The grunts.</param>
/// <param name="berzerkRobots">The BerzerkRobots.</param>
/// <param name="hulks">The hulks.</param>
/// <param name="electrodes">The electrodes.</param>
internal sealed class RobotVsElectrodeCollisionRule(
    IContactTest contactTest,
    GruntList grunts,
    BerzerkRobotList berzerkRobots,
    HulkList hulks,
    ElectrodeList electrodes) : ICollisionRule
{
    /// <inheritdoc />
    public IEnumerable<CollisionResult> Detect()
    {
        foreach (var grunt in grunts.GetAlive())
            if (FindTouchedElectrode(grunt) is { } electrode)
                yield return new GruntHitElectrodeResult(grunt, electrode);

        foreach (var robot in berzerkRobots.GetAlive())
            if (FindTouchedElectrode(robot) is { } electrode)
                yield return new BerzerkRobotHitElectrodeResult(robot, electrode);

        foreach (var hulk in hulks)
            if (FindTouchedElectrode(hulk) is { } electrode)
                yield return new HulkHitElectrodeResult(hulk, electrode);
    }

    /// <summary>Finds the first living electrode an entity is touching.</summary>
    /// <param name="walkerEntity">The grunt or hulk.</param>
    /// <returns>The electrode, or null when it touches none.</returns>
    private Electrode? FindTouchedElectrode(IEntity walkerEntity)
    {
        return electrodes.FindFirstAlive(electrode => contactTest.Touches(walkerEntity, electrode));
    }
}
