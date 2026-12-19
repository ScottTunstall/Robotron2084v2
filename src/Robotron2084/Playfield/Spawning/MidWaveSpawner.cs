using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemy.Enforcers;
using Robotron2084.Entities.Enemy.Gorfs;
using Robotron2084.Entities.Enemy.Grunts;
using Robotron2084.Entities.Enemy.Progs;
using Robotron2084.Entities.Enemy.Tanks;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Entities.Missiles.TankShells;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Spawning;

/// <summary>
///     Makes the things that robots make during a wave: a brain's missile, a spheroid's enforcer, a tank's shell and
///     so on.
/// </summary>
/// <remarks>
///     The wave-start spawn strategies (<see cref="IWaveSpawnStrategy" />) fill the field once. These are asked for by the robots
///     themselves,
///     one at a time. Where the ROM plays a sound when the thing is made, the spawner plays it too.
/// </remarks>
internal sealed class MidWaveSpawner
{
    private readonly PlayfieldEntities _playfieldEntities;
    private readonly PlayField _playField;
    private readonly Random _random;

    /// <summary>Makes a spawner for one field.</summary>
    /// <param name="playField">The field the things are made on, which also plays their sounds.</param>
    /// <param name="playfieldEntities">What is on the field, which the things are added to.</param>
    /// <param name="random">The field's random source.</param>
    public MidWaveSpawner(PlayField playField, PlayfieldEntities playfieldEntities, Random random)
    {
        _playField = playField;
        _playfieldEntities = playfieldEntities;
        _random = random;
    }

    /// <summary>
    ///     Gorf drops a grunt: it starts where Gorf is and falls to the ground, with no appear effect. A wave holds only
    ///     so many.
    /// </summary>
    /// <param name="from">Where the grunt starts, which is inside Gorf.</param>
    /// <param name="landing">Where the grunt ends up standing.</param>
    /// <remarks>
    ///     A new robot's drop (notes §138.2): there is no arcade routine for it. The grunt is kept inside the playfield, and
    ///     is not dropped at all when the wave
    ///     already holds as many grunts as it is allowed: the wave's own number (which the difficulty moves), or
    ///     <see cref="GorfTuning.MinGruntCount" /> if that is fewer.
    /// </remarks>
    public void SpawnGrunt(IntVector2 from, IntVector2 landing)
    {
        var waveParams = _playField.WaveParams;
        var gruntLimit = Math.Max(waveParams.GruntCount, GorfTuning.MinGruntCount);
        var isWaveFull = _playfieldEntities.Grunts.CountOnPlayfield() >= gruntLimit;
        if (isWaveFull)
            return;

        var bounds = _playField.GetPlayfieldBounds();
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GruntCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.GruntCollisionSize.Height);
        var x = Math.Clamp(from.X, bounds.X, bounds.Right - width);
        var startY = Math.Clamp(from.Y, bounds.Y, bounds.Bottom - height);
        var landingY = Math.Clamp(landing.Y, startY, bounds.Bottom - height);
        var grunt = new Grunt(_playField.EntityParams, new IntVector2(x, startY), _playField.WaveParams.GruntMoveDelay);
        grunt.BeginFall(landingY);
        _playfieldEntities.Grunts.Add(grunt);
    }

    /// <summary>Says whether a spheroid may drop another enforcer: there may be eight at most.</summary>
    /// <remarks>Original source: <c>ENFCNT</c> (notes §11).</remarks>
    public bool CanDropEnforcer()
    {
        return _playfieldEntities.Enforcers.CountOnPlayfield() < SpawnTuning.MaxEnforcers;
    }

    /// <summary>A spheroid drops an enforcer.</summary>
    /// <param name="position">Where the enforcer grows.</param>
    /// <remarks>Original source: <c>RRC11.ASM</c>, which asks for <c>ENDSND</c>.</remarks>
    public void SpawnEnforcer(IntVector2 position)
    {
        var enforcer = new Enforcer(_playField.EntityParams, position, _playField.WaveParams.EnforcerFireDelay);
        _playfieldEntities.Enforcers.Add(enforcer);
        _playField.PlaySoundFrom(SoundTables.EnforcerDropOff, enforcer.GetBounds());
    }

    /// <summary>Says whether an enforcer may fire another spark: there is a limit on how many may be in flight at once.</summary>
    public bool CanFireSpark()
    {
        return _playfieldEntities.Sparks.CountAlive() < SparkTuning.MaxActiveSparks;
    }

    /// <summary>An enforcer fires a spark at the player.</summary>
    /// <param name="origin">Where the spark starts.</param>
    /// <param name="playerPosition">Where the player is, which the spark is aimed at.</param>
    /// <remarks>
    ///     Original source: <c>RRC11.ASM</c> <c>ENFSHT</c>, which asks for <c>ENFSND</c>. The wall's edges are passed on for
    ///     its
    ///     rule that there is no sideways wobble when the player is near the left wall.
    /// </remarks>
    public void SpawnSpark(IntVector2 origin, IntVector2 playerPosition)
    {
        var spark = new Spark(_playField.EntityParams, origin, playerPosition, _playField.GetPlayfieldBounds());
        _playfieldEntities.Sparks.Add(spark);
        _playField.PlaySoundFrom(SoundTables.EnforcerShoot, spark.GetBounds());
    }

    /// <summary>Says whether a quark may drop another tank: there may be twenty at most.</summary>
    /// <remarks>Original source: <c>TNKCNT</c> (notes §11).</remarks>
    public bool CanDropTank()
    {
        return _playfieldEntities.Tanks.CountOnPlayfield() < SpawnTuning.MaxTanks;
    }

    /// <summary>A quark drops a tank. The tank is kept inside the playfield, because the quark can be against a wall.</summary>
    /// <param name="position">Where the quark is.</param>
    /// <returns>The new tank.</returns>
    /// <remarks>Original source: <c>RRTK4.ASM</c>, which asks for <c>TKDSND</c>.</remarks>
    public Tank SpawnTank(IntVector2 position)
    {
        Tank tank = new(_playField.EntityParams, Tank.GetPositionInside(_playField.GetPlayfieldBounds(), position),
            _playField.WaveParams.TankFireDelay, false);
        _playfieldEntities.Tanks.Add(tank);
        _playField.PlaySoundFrom(SoundTables.TankDrop, tank.GetBounds());
        return tank;
    }

    /// <summary>A tank fires a shell at, or at a wall near, the player.</summary>
    /// <param name="origin">The tank's top-left corner.</param>
    /// <remarks>
    ///     Original source: <c>RRTK4.ASM</c> <c>TNKFIR</c>, which asks for <c>TKFSND</c>. The wave's count of shells goes up
    ///     here, and only a laser hit brings it down (the fizzle bug, notes §53).
    /// </remarks>
    public void SpawnTankShell(IntVector2 origin)
    {
        _playField.TankShellLimit.CountShellFired();
        var tankShell = new TankShell(_playField.EntityParams, origin,
            new TankShellAimParams(_playField.PlayfieldPlayers.GetNearestPlayerPosition(origin), _playField.WaveParams.ShellSpeed, _playField.GetPlayfieldBounds()));
        _playfieldEntities.TankShells.Add(tankShell);
        _playField.PlaySoundFrom(SoundTables.TankFire, tankShell.GetBounds());
    }

    /// <summary>Says whether a brain may fire another cruise missile.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, <c>BCMCNT</c>.</remarks>
    public bool CanFireCruiseMissile()
    {
        return _playfieldEntities.CruiseMissiles.CountOnPlayfield() < CruiseMissileTuning.Max;
    }

    /// <summary>A brain fires a cruise missile at the player.</summary>
    /// <param name="origin">Where the missile starts.</param>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, which asks for <c>BSHSND</c>.</remarks>
    public void SpawnCruiseMissile(IntVector2 origin)
    {
        var cruiseMissile = new CruiseMissile(_playField.EntityParams, origin, _playField.PlayfieldPlayers.GetNearestPlayerPosition(origin));
        _playfieldEntities.CruiseMissiles.Add(cruiseMissile);
        _playField.PlaySoundFrom(SoundTables.BrainShoot, cruiseMissile.GetBounds());
    }

    /// <summary>A brain's touch turns a family member into a prog where they stand.</summary>
    /// <param name="position">Where the family member stood.</param>
    /// <param name="kind">Which family member it was, since the prog keeps their look.</param>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BMUT</c> and <c>PROGST</c>.</remarks>
    public void SpawnProg(IntVector2 position, FamilyMemberKind kind)
    {
        _playfieldEntities.Progs.Add(new Prog(_playField.EntityParams, position, kind));
    }

    /// <summary>A Gorf comes on to drop the grunts a Gorf that was shot did not drop.</summary>
    /// <param name="gruntsOwed">How many grunts it drops.</param>
    /// <param name="dropIntervalSteps">How many steps there are between its drops.</param>
    /// <remarks>
    ///     Port only (notes §152).
    /// </remarks>
    public void SpawnReturningGorf(int gruntsOwed, int dropIntervalSteps)
    {
        _playfieldEntities.Gorfs.Add(new Gorf(_playField.EntityParams, new GorfPlayfieldParams(_playField.GetPlayfieldBounds()),
            new GorfDropParams(_playField.WaveParams.MaxDropsX2, gruntsOwed, dropIntervalSteps)));
    }

    /// <summary>
    ///     A brain has finished reprogramming a family member or, in a two-player simultaneous game, a player (port only,
    ///     notes §158): the prog they turn into appears where they stand.
    /// </summary>
    /// <param name="victim">The family member or player.</param>
    public void SpawnProg(IBrainVictim victim)
    {
        _playfieldEntities.Progs.Add(victim.CreateProg(_playField.EntityParams));
    }
}
