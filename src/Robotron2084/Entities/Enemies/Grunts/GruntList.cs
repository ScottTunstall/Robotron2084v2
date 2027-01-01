using System.Diagnostics.CodeAnalysis;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;

namespace Robotron2084.Entities.Enemies.Grunts;

/// <summary>The grunts on the field.</summary>
public sealed class GruntList : EntityList<Grunt>
{
    /// <summary>
    ///     Gets the average time all the living grunts' steps take on one beat. A grunt waits a random number of beats up to
    ///     its longest wait, so on average it waits half of one more than that.
    /// </summary>
    /// <param name="stepTime">How long one step takes, in any unit of time.</param>
    [SuppressMessage("Minor Code Smell", "S3267:Loops should be simplified with LINQ expressions",
        Justification = "Asked during play: LINQ would make an iterator on every call.")]
    public int GetAverageStepTime(int stepTime)
    {
        var time = 0;
        foreach (var grunt in this)
            if (grunt.IsAlive())
                time += 2 * stepTime / (grunt.MoveIntervalMaxBeats + 1);

        return time;
    }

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
