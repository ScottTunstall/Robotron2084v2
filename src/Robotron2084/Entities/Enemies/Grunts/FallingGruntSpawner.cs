using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Grunts;

/// <summary>Puts the grunts that Gorf drops on the playfield, falling to the ground.</summary>
internal sealed class FallingGruntSpawner
{
    private readonly PlayField _playField;
    private readonly GruntList _grunts;

    /// <summary>Makes a spawner for one playfield.</summary>
    /// <param name="playField">The playfield.</param>
    /// <param name="grunts">The grunts on the playfield, which new ones are added to.</param>
    public FallingGruntSpawner(PlayField playField, GruntList grunts)
    {
        _playField = playField;
        _grunts = grunts;
    }

    /// <summary>
    ///     Gorf drops a grunt: it starts where Gorf is and falls to the ground, with no appear effect. A wave holds only
    ///     so many.
    /// </summary>
    /// <param name="from">Where the grunt starts, which is inside Gorf.</param>
    /// <param name="landing">Where the grunt ends up standing.</param>
    /// <remarks>
    ///     A new robot's drop (notes §138.2): there is no arcade routine for it. The grunt is kept inside the playfield, and
    ///     is not dropped at all when the wave already holds as many grunts as it is allowed: the wave's own number (which
    ///     the difficulty moves), or <see cref="GorfTuning.MinGruntCount" /> if that is fewer.
    /// </remarks>
    public void Spawn(IntVector2 from, IntVector2 landing)
    {
        var waveParams = _playField.WaveParams;
        var gruntLimit = Math.Max(waveParams.GruntCount, GorfTuning.MinGruntCount);
        var isWaveFull = _grunts.CountOnPlayfield() >= gruntLimit;
        if (isWaveFull)
            return;

        var bounds = _playField.GetPlayfieldBounds();
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GruntCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GruntCollisionSize.Height);
        var x = Math.Clamp(from.X, bounds.X, bounds.Right - width);
        var startY = Math.Clamp(from.Y, bounds.Y, bounds.Bottom - height);
        var landingY = Math.Clamp(landing.Y, startY, bounds.Bottom - height);
        var grunt = new Grunt(_playField.EntityParams, new IntVector2(x, startY), waveParams.GruntMoveDelay);
        grunt.BeginFall(landingY);
        _grunts.Add(grunt);
    }
}
