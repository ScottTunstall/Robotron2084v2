using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;

namespace Robotron2084.Entities.Enemies.Grunts;

/// <summary>The grunts on the field.</summary>
public sealed class GruntList : EntityList<Grunt>
{
    /// <summary>Gets the shortest wait, in beats, between steps of any living grunt, at the speed the grunts have reached.</summary>
    /// <param name="whenNoGrunts">The answer when no grunt is alive.</param>
    /// <returns>The smallest of the grunts' waits: the fastest grunt's.</returns>
    public int GetFastestMoveInterval(int whenNoGrunts)
    {
        return this.Where(grunt => grunt.IsAlive()).Select(grunt => grunt.MoveIntervalMaxBeats).DefaultIfEmpty(whenNoGrunts).Min();
    }

    /// <summary>Says whether any grunt took a step in the last tick.</summary>
    /// <returns>True when at least one grunt stepped.</returns>
    public bool HasAnyStepped()
    {
        foreach (var grunt in this)
            if (grunt.SteppedThisUpdate)
                return true;

        return false;
    }

    /// <summary>Makes every living grunt a little faster, as happens each time a grunt dies.</summary>
    /// <param name="floorBeats">The fewest beats a grunt may be brought down to.</param>
    public void SpeedUpAlive(int floorBeats)
    {
        foreach (var grunt in this.Where(grunt => grunt.IsAlive()))
            grunt.SpeedUp(floorBeats);
    }

    /// <summary>Makes every living grunt faster as the wave goes on.</summary>
    /// <param name="floorBeats">The fewest beats a grunt may be brought down to.</param>
    /// <param name="stepBeats">How many beats each grunt's longest wait is cut by.</param>
    public void SpeedUpAliveAsWaveGoesOn(int floorBeats, int stepBeats)
    {
        foreach (var grunt in this.Where(grunt => grunt.IsAlive()))
            grunt.SpeedUpAsWaveGoesOn(floorBeats, stepBeats);
    }

    /// <summary>Finds the electrodes the living grunts are walking onto, grunt by grunt.</summary>
    /// <param name="electrodes">The electrodes.</param>
    /// <returns>One result for each grunt that touches an electrode, found one at a time.</returns>
    internal IEnumerable<GruntHitElectrodeResult> GetElectrodeHits(ElectrodeList electrodes)
    {
        foreach (var grunt in this)
            if (grunt.GetElectrodeHit(electrodes) is { } hit)
                yield return hit;
    }
}
