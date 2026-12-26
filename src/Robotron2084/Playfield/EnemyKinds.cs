using System.Collections.Frozen;
using System.Collections.Immutable;
using Robotron2084.Audio;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Enemies.Terminators;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.ScoreBursts;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;

namespace Robotron2084.Playfield;

/// <summary>The list of enemy kinds, with a row for each. It is the one place that a kind is declared (notes §119).</summary>
/// <remarks>
///     <para>
///         The order of <see cref="All" /> matters. It is the order the arcade's own collision code deals with lasers in,
///         and a laser is used up by the first thing it
///         meets, so it cannot hit two things in one tick. The electrode's row is first for that reason (notes §61).
///     </para>
///     <para>
///         To add a kind of enemy: write its class, add its animation frames, add a <see cref="EnemyKind" /> value and a
///         row here, add a list for it and a
///         <c>GetList</c> case in <see cref="PlayfieldEntities" />, add that list to the field's update and draw orders, and add
///         it to <c>GetNearestLivingRobotPosition</c>.
///         A test fails until the enum, this list, the field's list orders and its own tables all agree. Nothing more is
///         needed, unless the kind does something
///         new: a way of dealing with a laser that no row here does, a meeting with the electrodes that the two existing
///         ones do not have, or a way of killing the
///         player that the player's rules do not already cover.
///     </para>
/// </remarks>
public static class EnemyKinds
{
    /// <summary>The place of the tanks in the order things are put on the field. The family comes straight after them.</summary>
    private const int LastSpawnOrderBeforeFamily = 3;

    // RobotListSetUpOrder below is the order the arcade sets the kinds up in at the start of a wave: the hulks, the brains,
    // the tanks and then the grunts (ROM: RRG23.ASM PLS0A, JSR HULKST / BRNST / TANKST ... RINIT; disassembly $2831 onwards).
    // The author's own BerzerkRobot is put after the grunts, since it is a grunt in all but looks.
    /// <summary>Every kind, in the order the arcade's collision code deals with them.</summary>
    public static readonly IReadOnlyList<EnemyKindRow> All =
    [
        // The electrodes come first, and a laser that reaches one is spent on it.
        new(EnemyKind.Electrode,
            static parameters => parameters.ElectrodeCount,
            ScoreValues.Electrode,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            SoundTables.PostKill,
            Spawn: new WaveStartElectrodeSpawnStrategy(),
            WaveStartSpawnOrder: 4,
            IsChasedByDemoPlayer: false,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        new(EnemyKind.Grunt,
            static parameters => parameters.GruntCount,
            ScoreValues.Grunt,
            static (playField, targetEntity, direction) =>
            {
                playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction);
                // Every grunt death — a laser's or an electrode's — speeds up the survivors (ROM $3A94).
                playField.SpeedUpGrunts();
            },
            SoundTables.RobotHit,
            true,
            new WaveStartGruntSpawnStrategy(),
            RobotListSetUpOrder: 4,
            WaveStartSpawnOrder: 5,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        // A hulk is never killed and never scored: the laser only knocks it back (RRH11 HULKIL). Walking into a
        // protected player does not kill it either; every other kind but the shots dies.
        new(EnemyKind.Hulk,
            static parameters => parameters.HulkCount,
            0,
            static (playField, targetEntity, direction) => targetEntity.GetAs<Hulk>().ApplyKnockback(direction),
            SoundTables.HulkHit,
            true,
            new WaveStartHulkSpawnStrategy(),
            RobotListSetUpOrder: 1,
            WaveStartSpawnOrder: 1),

        // A spheroid and a quark play their OWN burst instead of the strip explosion (CIRKP/SQKIL, notes §64).
        new(EnemyKind.Spheroid,
            static parameters => parameters.SpheroidCount,
            ScoreValues.Spheroid,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithScoreBurst(targetEntity,
                ScoreBurst.CreateForSpheroid(playField.TextureSet, targetEntity.GetBounds())),
            SoundTables.CircleKill,
            Spawn: new WaveStartSpheroidSpawnStrategy(),
            WaveStartSpawnOrder: 7,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true,
            UnscoredKill: static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithScoreBurst(targetEntity,
                ScoreBurst.CreateForSpheroid(playField.TextureSet, targetEntity.GetBounds(), false))),

        new(EnemyKind.Enforcer,
            null,
            ScoreValues.Enforcer,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            SoundTables.EnforcerKill,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        new(EnemyKind.Quark,
            static parameters => parameters.QuarkCount,
            ScoreValues.Quark,
            static (playField, targetEntity, direction) =>
                playField.PlayfieldEffects.KillWithScoreBurst(targetEntity, ScoreBurst.CreateForQuark(playField.TextureSet, targetEntity.GetBounds())),
            SoundTables.SquareKill,
            Spawn: new WaveStartQuarkSpawnStrategy(),
            WaveStartSpawnOrder: 8,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true,
            UnscoredKill: static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithScoreBurst(targetEntity,
                ScoreBurst.CreateForQuark(playField.TextureSet, targetEntity.GetBounds(), false))),

        // The wave table brings no tanks, but a death keeps the ones that were alive (notes §134).
        new(EnemyKind.Tank,
            static parameters => parameters.TankCount,
            ScoreValues.Tank,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            SoundTables.TankKill,
            Spawn: new WaveStartTankSpawnStrategy(),
            RobotListSetUpOrder: 3,
            WaveStartSpawnOrder: 3,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        // A brain killed MID-reprogram releases its victim — the field's own family member phase does that (notes §90).
        new(EnemyKind.Brain,
            static parameters => parameters.BrainCount,
            ScoreValues.Brain,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            SoundTables.BrainKill,
            true,
            new WaveStartBrainSpawnStrategy(),
            RobotListSetUpOrder: 2,
            WaveStartSpawnOrder: 2,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        new(EnemyKind.Prog,
            null,
            ScoreValues.Prog,
            static (playField, targetEntity, direction) =>
            {
                playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction);
                // Port only: a prog that was a player leaves a skull where it dies (notes §158).
                if (targetEntity is Prog { FormerPlayer: not null } prog)
                    playField.PlayfieldEffects.LeaveSkull(prog.Position);
            },
            SoundTables.ProgKill,
            true,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        // The shots are removed at once: no explosion and no death of their own, but each has its own sound.
        new(EnemyKind.Spark,
            null,
            ScoreValues.Spark,
            static (playField, targetEntity, direction) => targetEntity.GetAs<IRemovable>().Kill(),
            SoundTables.SparkKill,
            true,
            IsChasedByDemoPlayer: false),

        new(EnemyKind.TankShell,
            null,
            ScoreValues.TankShell,
            static (playField, targetEntity, direction) =>
            {
                targetEntity.GetAs<IRemovable>().Kill();
                // Only a laser kill gives one of the wave's shells back (the fizzle bug, notes §53).
                playField.TankShellLimit.CountShellDestroyed();
            },
            SoundTables.ShellKill,
            true,
            IsChasedByDemoPlayer: false),

        new(EnemyKind.CruiseMissile,
            null,
            ScoreValues.CruiseMissile,
            static (playField, targetEntity, direction) => targetEntity.GetAs<IRemovable>().Kill(),
            SoundTables.CruiseMissileKill,
            true),

        // The author's own robot (notes §138): it dies to a laser as a grunt does, without the grunts' speed-up.
        new(EnemyKind.BerzerkRobot,
            static parameters => parameters.BerzerkRobotCount,
            ScoreValues.BerzerkRobot,
            static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            SoundTables.RobotHit,
            true,
            new WaveStartBerzerkRobotSpawnStrategy(),
            RobotListSetUpOrder: 5,
            WaveStartSpawnOrder: 6,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true),

        // Port only (notes §167): nothing happens to an EvilOtto that is hit. The laser is spent on it, and it scores nothing.
        new(EnemyKind.EvilOtto,
            null,
            0,
            static (playField, targetEntity, direction) => { },
            SoundTables.HulkHit,
            true,
            IsChasedByDemoPlayer: false),

        // Port only (notes §175): it takes several hits. They all come in through the doors, so a wave never starts with any.
        new(EnemyKind.Terminator,
            null,
            ScoreValues.Terminator,
            static (playField, targetEntity, direction) =>
            {
                if (targetEntity.GetAs<Terminator>().TakeHit())
                    playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction);
            },
            SoundTables.RobotHit,
            true,
            DiesTouchingInvinciblePlayer: true,
            DiesTouchingEvilOtto: true,
            UnscoredKill: static (playField, targetEntity, direction) => playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction),
            WoundSound: SoundTables.HulkHit),

        // Port only (notes §175): it takes a lot of hits. It is too big to die of touching anything.
        new(EnemyKind.HunterKiller,
            null,
            ScoreValues.HunterKiller,
            static (playField, targetEntity, direction) =>
            {
                if (targetEntity.GetAs<HunterKiller>().TakeHit())
                    playField.PlayfieldEffects.KillWithStripExplosion(targetEntity, direction);
            },
            SoundTables.TankKill,
            true,
            WoundSound: SoundTables.HulkHit),

        new(EnemyKind.HunterKillerLaser,
            null,
            ScoreValues.HunterKillerLaser,
            static (playField, targetEntity, direction) => targetEntity.GetAs<IRemovable>().Kill(),
            SoundTables.SparkKill,
            true,
            IsChasedByDemoPlayer: false)
    ];

    /// <summary>Every kind's row, found by its kind. A kind with two rows stops the game as it starts.</summary>
    private static readonly FrozenDictionary<EnemyKind, EnemyKindRow> RowsByKind = All.ToFrozenDictionary(row => row.Kind);

    /// <summary>The kinds a player who is protected after a death kills by touching, in the arcade's order.</summary>
    public static ImmutableArray<EnemyKindRow> KindsThatDieTouchingInvinciblePlayer { get; } =
        [.. All.Where(kind => kind.DiesTouchingInvinciblePlayer)];

    /// <summary>The kinds an EvilOtto kills by touching them, in the arcade's order. Port only.</summary>
    public static ImmutableArray<EnemyKindRow> KindsThatDieTouchingEvilOtto { get; } = [.. All.Where(kind => kind.DiesTouchingEvilOtto)];

    /// <summary>The kinds that kill a player who touches them, in the arcade's order.</summary>
    public static ImmutableArray<EnemyKindRow> KindsThatKillPlayerOnContact { get; } = [.. All.Where(kind => kind.KillsPlayerOnContact)];

    /// <summary>The kinds the attract demo's player chases.</summary>
    public static ImmutableArray<EnemyKindRow> KindsChasedByDemoPlayer { get; } = [.. All.Where(kind => kind.IsChasedByDemoPlayer)];

    /// <summary>The kinds put on the field before the family as a wave is set up, in the arcade's order.</summary>
    public static ImmutableArray<EnemyKindRow> KindsPutDownBeforeFamily { get; } =
        [.. All.Where(kind => kind.WaveStartSpawnOrder <= LastSpawnOrderBeforeFamily).OrderBy(kind => kind.WaveStartSpawnOrder)];

    /// <summary>The kinds put on the field after the family as a wave is set up, in the arcade's order.</summary>
    public static ImmutableArray<EnemyKindRow> KindsPutDownAfterFamily { get; } =
        [.. All.Where(kind => kind.WaveStartSpawnOrder > LastSpawnOrderBeforeFamily).OrderBy(kind => kind.WaveStartSpawnOrder)];

    /// <summary>
    ///     The kinds on the arcade's robot list, in the order its appear loop meets them: the kind set up last comes first.
    /// </summary>
    public static ImmutableArray<EnemyKindRow> KindsOnRobotListInAppearOrder { get; } =
        [.. All.Where(kind => kind.IsOnRobotList()).OrderByDescending(kind => kind.RobotListSetUpOrder)];

    /// <summary>Finds the row for a kind.</summary>
    /// <param name="kind">The kind to look up.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind has no row.</exception>
    public static EnemyKindRow GetInfo(EnemyKind kind)
    {
        if (RowsByKind.TryGetValue(kind, out var row))
            return row;

        throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind has no row in the table.");
    }
}
