using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Enemies.Terminators;
using Robotron2084.Entities.Missiles.CruiseMissiles;
using Robotron2084.Entities.Missiles.HunterKillerLasers;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Entities.Missiles.TankShells;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     The robot registry's guard tests (notes §119). Adding a kind is meant to be one entity class plus one
///     <see cref="EnemyKinds" /> row, so every table in the playfield that a new kind must appear in is checked here
///     against <see cref="EnemyKind" /> — and the facts a kind declares (its wave count, its score, whether touching
///     it is fatal) are checked against a hand-written table, so a new kind cannot be added without a deliberate
///     decision about each of them.
/// </summary>
public sealed class PlayFieldEnemyRegistryTests
{
    /// <summary>
    ///     The lists the update and draw passes hold that no enemy kind owns: the family, its two markers,
    ///     the explosions, the spheroid/quark bursts and the Gorfs (which no wave brings).
    /// </summary>
    private const int NonRobotLists = 6;

    /// <summary>
    ///     The entity class each kind's list holds — the hand-written half of the registry, so wiring a
    ///     kind to the wrong list cannot pass unnoticed.
    /// </summary>
    private static readonly (EnemyKind Kind, Type EntityType)[] ExpectedEntityTypes =
    [
        (EnemyKind.Electrode, typeof(Electrode)),
        (EnemyKind.Grunt, typeof(Grunt)),
        (EnemyKind.Hulk, typeof(Hulk)),
        (EnemyKind.Spheroid, typeof(Spheroid)),
        (EnemyKind.Enforcer, typeof(Enforcer)),
        (EnemyKind.Quark, typeof(Quark)),
        (EnemyKind.Tank, typeof(Tank)),
        (EnemyKind.Brain, typeof(Brain)),
        (EnemyKind.Prog, typeof(Prog)),
        (EnemyKind.Spark, typeof(Spark)),
        (EnemyKind.TankShell, typeof(TankShell)),
        (EnemyKind.CruiseMissile, typeof(CruiseMissile)),
        (EnemyKind.BerzerkRobot, typeof(BerzerkRobot)),
        (EnemyKind.EvilOtto, typeof(EvilOtto)),
        (EnemyKind.Terminator, typeof(Terminator)),
        (EnemyKind.HunterKiller, typeof(HunterKiller)),
        (EnemyKind.HunterKillerLaser, typeof(HunterKillerLaser))
    ];

    /// <summary>
    ///     What one laser kill of each kind is worth (notes §11.3). A hulk is indestructible and an
    ///     electrode scores nothing, so both are worth 0.
    /// </summary>
    private static readonly (EnemyKind Kind, int Score)[] ExpectedScores =
    [
        (EnemyKind.Electrode, ScoreValues.Electrode),
        (EnemyKind.Grunt, ScoreValues.Grunt),
        (EnemyKind.Hulk, 0),
        (EnemyKind.Spheroid, ScoreValues.Spheroid),
        (EnemyKind.Enforcer, ScoreValues.Enforcer),
        (EnemyKind.Quark, ScoreValues.Quark),
        (EnemyKind.Tank, ScoreValues.Tank),
        (EnemyKind.Brain, ScoreValues.Brain),
        (EnemyKind.Prog, ScoreValues.Prog),
        (EnemyKind.Spark, ScoreValues.Spark),
        (EnemyKind.TankShell, ScoreValues.TankShell),
        (EnemyKind.CruiseMissile, ScoreValues.CruiseMissile),
        (EnemyKind.BerzerkRobot, ScoreValues.BerzerkRobot),
        (EnemyKind.EvilOtto, 0),
        (EnemyKind.Terminator, ScoreValues.Terminator),
        (EnemyKind.HunterKiller, ScoreValues.HunterKiller),
        (EnemyKind.HunterKillerLaser, ScoreValues.HunterKillerLaser)
    ];

    /// <summary>
    ///     The kinds a touch from the player kills them. The electrode is NOT one of them: it has its own
    ///     phase (<c>ResolvePlayerVsElectrodeCollision</c>), which also destroys the post.
    /// </summary>
    private static readonly EnemyKind[] FatalOnContact =
    [
        EnemyKind.Grunt,
        EnemyKind.Hulk,
        EnemyKind.Brain,
        EnemyKind.Prog,
        EnemyKind.Spark,
        EnemyKind.TankShell,
        EnemyKind.CruiseMissile,
        EnemyKind.BerzerkRobot,
        EnemyKind.EvilOtto,
        EnemyKind.Terminator,
        EnemyKind.HunterKiller,
        EnemyKind.HunterKillerLaser
    ];

    /// <summary>
    ///     The kinds the wave table brings, and the count each row must read.
    ///     Every other kind is made by another robot, so it has no wave count.
    /// </summary>
    private static readonly (EnemyKind Kind, Func<WaveParams, int> Count)[] WaveBrought =
    [
        (EnemyKind.Electrode, static waveParams => waveParams.ElectrodeCount),
        (EnemyKind.Grunt, static waveParams => waveParams.GruntCount),
        (EnemyKind.Hulk, static waveParams => waveParams.HulkCount),
        (EnemyKind.Spheroid, static waveParams => waveParams.SpheroidCount),
        (EnemyKind.Quark, static waveParams => waveParams.QuarkCount),
        (EnemyKind.Tank, static waveParams => waveParams.TankCount),
        (EnemyKind.Brain, static waveParams => waveParams.BrainCount),
        (EnemyKind.BerzerkRobot, static waveParams => waveParams.BerzerkRobotCount)
    ];

    [Fact]
    public void AKindsListRefusesToGuessWhenTheKindHasNoList()
    {
        var playField = CreateField();

        Assert.Throws<ArgumentOutOfRangeException>(() => playField.PlayfieldEntities.GetEntities((EnemyKind)999));
    }

    [Fact]
    public void EveryKindHasExactlyOneRow_InTheEnumsOrder()
    {
        var kinds = Enum.GetValues<EnemyKind>();

        Assert.Equal(kinds.Length, EnemyKinds.All.Count);
        for (var index = 0; index < kinds.Length; index++)
        {
            // The order of `All` is behaviour: it is the order the laser phases resolve in.
            Assert.Equal(kinds[index], EnemyKinds.All[index].Kind);
            Assert.Equal(kinds[index], EnemyKinds.GetInfo(kinds[index]).Kind);
        }
    }

    [Fact]
    public void EveryKindsListHoldsThatKindsEntityType()
    {
        var playField = CreateField();

        Assert.Equal(Enum.GetValues<EnemyKind>().Length, ExpectedEntityTypes.Length);
        foreach (var (kind, entityType) in ExpectedEntityTypes)
        {
            // Each kind has its own list type (GruntList, TankList, ...), built on EntityList<T> of that kind's entity.
            var listType = playField.PlayfieldEntities.GetEntities(kind).GetType();
            var baseListType = listType.BaseType!;
            Assert.Equal(typeof(EntityList<>), baseListType.GetGenericTypeDefinition());
            Assert.Equal(entityType, Assert.Single(baseListType.GetGenericArguments()));
        }
    }

    [Fact]
    public void EveryKindsListIsWalkedOnceAndDrawnOnce()
    {
        var playField = CreateField();
        IEntityList<IEntity>[] robotLists = [.. Enum.GetValues<EnemyKind>().Select(playField.PlayfieldEntities.GetEntities)];

        // One list per kind: no two kinds share a list, and none is missing.
        Assert.Equal(Enum.GetValues<EnemyKind>().Length, robotLists.Distinct().Count());

        // The update pass holds every kind's list, plus the lists no kind owns, and no list twice.
        Assert.Equal(robotLists.Length + NonRobotLists, playField.PlayfieldEntities.UpdateOrder.Length);
        Assert.Equal(playField.PlayfieldEntities.UpdateOrder.Length, playField.PlayfieldEntities.UpdateOrder.Distinct().Count());
        foreach (var list in robotLists)
            Assert.Contains(list, playField.PlayfieldEntities.UpdateOrder);

        // The two draw passes hold every walked list exactly once between them, so nothing is invisible.
        IEntityList<IEntity>[] drawn = [.. playField.PlayfieldEntities.DrawOrderBehindShots, .. playField.PlayfieldEntities.DrawOrderInFrontOfShots];
        Assert.Equal(playField.PlayfieldEntities.UpdateOrder.Length, drawn.Length);
        Assert.Equal(playField.PlayfieldEntities.UpdateOrder.Length, drawn.Distinct().Count());
        foreach (var list in playField.PlayfieldEntities.UpdateOrder)
            Assert.Contains(list, drawn);
    }

    [Fact]
    public void EveryRowsScoreIsTheKindsScoreValue()
    {
        Assert.Equal(Enum.GetValues<EnemyKind>().Length, ExpectedScores.Length);

        foreach (var (kind, score) in ExpectedScores)
            Assert.Equal(score, EnemyKinds.GetInfo(kind).Score);
    }

    [Fact]
    public void OnlyTheKindsThatBumpIntoThePlayerAreFatalToTouch()
    {
        foreach (var kind in Enum.GetValues<EnemyKind>())
            Assert.Equal(FatalOnContact.Contains(kind), EnemyKinds.GetInfo(kind).KillsPlayerOnContact);
    }

    [Fact]
    public void OnlyTheWaveBroughtKindsHaveAWaveCount_AndEachReadsItsOwnCount()
    {
        var waveParams = OneOfEverything();

        foreach (var (kind, count) in WaveBrought)
        {
            var row = EnemyKinds.GetInfo(kind).WaveCount;

            Assert.NotNull(row);
            Assert.Equal(count(waveParams), row(waveParams));
        }

        foreach (var kind in Enum.GetValues<EnemyKind>())
        {
            var waveBrought = WaveBrought.Any(entry => entry.Kind == kind);

            Assert.Equal(waveBrought, EnemyKinds.GetInfo(kind).WaveCount is not null);
            // A kind the wave brings builds the wave's own; a child build is its parent's business.
            Assert.Equal(waveBrought, EnemyKinds.GetInfo(kind).Spawn is not null);
        }
    }

    private static PlayField CreateField()
    {
        return new PlayFieldBuilder().WithParameters(new WaveParams(1)).WithSeed(99).Build();
    }

    private static WaveParams OneOfEverything()
    {
        return new WaveParams(
            1,
            2,
            3,
            HulkCount: 5,
            BrainCount: 7,
            SpheroidCount: 11,
            QuarkCount: 13,
            TankCount: 17,
            BerzerkRobotCount: 19);
    }
}
