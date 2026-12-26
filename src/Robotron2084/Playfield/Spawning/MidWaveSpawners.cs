using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Enemies.Terminators;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Entities.Missiles.HunterKillerLasers;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Entities.Missiles.TankShells;

namespace Robotron2084.Playfield.Spawning;

/// <summary>The spawners of the things that robots make during a wave, and of the robots that come in through a door one kind at a time: one for each kind.</summary>
/// <remarks>
///     The wave-start spawn strategies (<see cref="IWaveStartSpawnStrategy" />) fill the playfield once. These are asked by the
///     robots themselves, for one thing at a time; only the EvilOttos, the Terminators and the hunter killer are asked for by the doorways. Where the ROM plays a sound when the thing is made, its spawner plays it
///     too.
/// </remarks>
internal sealed class MidWaveSpawners
{
    /// <summary>Makes the spawners for one playfield.</summary>
    /// <param name="playField">The playfield the things are made on, which also plays their sounds.</param>
    /// <param name="playfieldEntities">What is on the playfield, which the things are added to.</param>
    public MidWaveSpawners(PlayField playField, PlayfieldEntities playfieldEntities)
    {
        FallingGruntSpawner = new FallingGruntSpawner(playField, playfieldEntities.Grunts);
        EnforcerSpawner = new EnforcerSpawner(playField, playfieldEntities.Enforcers);
        SparkSpawner = new SparkSpawner(playField, playfieldEntities.Sparks);
        TankSpawner = new TankSpawner(playField, playfieldEntities.Tanks);
        TankShellSpawner = new TankShellSpawner(playField, playfieldEntities.TankShells);
        CruiseMissileSpawner = new CruiseMissileSpawner(playField, playfieldEntities.CruiseMissiles);
        ProgSpawner = new ProgSpawner(playField.EntityParams, playfieldEntities.Progs);
        EvilOttoSpawner = new EvilOttoSpawner(playField, playfieldEntities.EvilOttos);
        TerminatorSpawner = new TerminatorSpawner(playField, playfieldEntities.Terminators);
        HunterKillerSpawner = new HunterKillerSpawner(playField, playfieldEntities.HunterKillers);
        HunterKillerLaserSpawner = new HunterKillerLaserSpawner(playField, playfieldEntities.HunterKillerLasers);
    }

    /// <summary>Makes the grunts that Gorf drops.</summary>
    public FallingGruntSpawner FallingGruntSpawner { get; }

    /// <summary>Makes the enforcers that spheroids drop.</summary>
    public EnforcerSpawner EnforcerSpawner { get; }

    /// <summary>Makes the sparks that enforcers fire.</summary>
    public SparkSpawner SparkSpawner { get; }

    /// <summary>Makes the tanks that quarks drop.</summary>
    public TankSpawner TankSpawner { get; }

    /// <summary>Makes the shells that tanks fire.</summary>
    public TankShellSpawner TankShellSpawner { get; }

    /// <summary>Makes the cruise missiles that brains fire.</summary>
    public CruiseMissileSpawner CruiseMissileSpawner { get; }

    /// <summary>Makes the progs that brains make.</summary>
    public ProgSpawner ProgSpawner { get; }

    /// <summary>Makes the EvilOttos that come in through a door.</summary>
    public EvilOttoSpawner EvilOttoSpawner { get; }

    /// <summary>Makes the Terminators that come in through a door.</summary>
    public TerminatorSpawner TerminatorSpawner { get; }

    /// <summary>Makes the hunter killer that comes in through the top wall.</summary>
    public HunterKillerSpawner HunterKillerSpawner { get; }

    /// <summary>Makes the lasers that hunter killers fire.</summary>
    public HunterKillerLaserSpawner HunterKillerLaserSpawner { get; }
}
