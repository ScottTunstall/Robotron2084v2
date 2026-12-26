using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Enforcers;
using Robotron2084.Entities.Enemies.EvilOttos;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Enemies.Progs;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>An EvilOtto kills the electrodes and the robots it touches, apart from the hulks, and nobody scores for it (port only; notes §167).</summary>
public sealed class EvilOttoKillsTests
{
    private static readonly IntVector2 Spot = new(100, 100);

    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    /// <summary>How to put one of each kind on the spot where the EvilOtto is.</summary>
    private static readonly Dictionary<EnemyKind, Action<PlayfieldEntities, EntityParams>> AddEnemyByKind = new()
    {
        [EnemyKind.Electrode] = static (entities, _) => entities.Electrodes.Add(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, Spot)),
        [EnemyKind.Grunt] = static (entities, entityParams) => entities.Grunts.Add(new Grunt(entityParams, Spot, 15)),
        [EnemyKind.BerzerkRobot] = static (entities, entityParams) => entities.BerzerkRobots.Add(new BerzerkRobot(entityParams, Spot)),
        [EnemyKind.Spheroid] = static (entities, entityParams) => entities.Spheroids.Add(new Spheroid(entityParams, Spot, 10, 24)),
        [EnemyKind.Enforcer] = static (entities, entityParams) => entities.Enforcers.Add(new Enforcer(entityParams, Spot, 24)),
        [EnemyKind.Quark] = static (entities, entityParams) => entities.Quarks.Add(new Quark(entityParams, Spot, new QuarkWaveParams(10, 1))),
        [EnemyKind.Tank] = static (entities, entityParams) => entities.Tanks.Add(new Tank(entityParams, Spot, 10, true)),
        [EnemyKind.Brain] = static (entities, entityParams) => entities.Brains.Add(new Brain(entityParams, Spot, new BrainWaveParams(1, 40), 0)),
        [EnemyKind.Prog] = static (entities, entityParams) => entities.Progs.Add(new Prog(entityParams, Spot, FamilyMemberKind.Daddy))
    };

    [Theory]
    [InlineData(EnemyKind.Electrode)]
    [InlineData(EnemyKind.Grunt)]
    [InlineData(EnemyKind.BerzerkRobot)]
    [InlineData(EnemyKind.Spheroid)]
    [InlineData(EnemyKind.Enforcer)]
    [InlineData(EnemyKind.Quark)]
    [InlineData(EnemyKind.Tank)]
    [InlineData(EnemyKind.Brain)]
    [InlineData(EnemyKind.Prog)]
    public void WhatItTouchesDies_AndNobodyScores(EnemyKind enemyKind)
    {
        var playField = CreateFieldWithEvilOtto();
        var enemy = AddEnemy(playField, enemyKind);

        playField.Update(OneTick);

        Assert.False(enemy.IsAlive());
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.ScoreBoard.Score);
        Assert.True(playField.PlayfieldEntities.EvilOttos[0].IsAlive());
    }

    [Fact]
    public void AHulkItTouchesIsNotHarmed()
    {
        var playField = CreateFieldWithEvilOtto();
        var hulk = new Hulk(playField.EntityParams, Spot, 8, static () => IntVector2.Zero);
        playField.PlayfieldEntities.Hulks.Add(hulk);

        playField.Update(OneTick);

        Assert.True(hulk.IsAlive());
    }

    [Fact]
    public void AFamilyMemberItTouchesIsNotHarmed()
    {
        var playField = CreateFieldWithEvilOtto();
        var familyMember = new FamilyMember(playField.EntityParams, Spot, FamilyMemberKind.Mommy);
        playField.PlayfieldEntities.FamilyList.Add(familyMember);

        playField.Update(OneTick);

        Assert.True(familyMember.IsAlive());
    }

    [Fact]
    public void ItKillsEveryRobotAndElectrode_ButNotTheHulksTheHunterKillerTheShotsOrAnotherEvilOtto()
    {
        EnemyKind[] spared =
        [
            EnemyKind.Hulk, EnemyKind.Spark, EnemyKind.TankShell, EnemyKind.CruiseMissile, EnemyKind.EvilOtto, EnemyKind.HunterKiller,
            EnemyKind.HunterKillerLaser
        ];

        foreach (var enemyKindRow in EnemyKinds.All)
            Assert.Equal(!spared.Contains(enemyKindRow.Kind), enemyKindRow.DiesTouchingEvilOtto);
    }

    [Theory]
    [InlineData(EnemyKind.Spheroid)]
    [InlineData(EnemyKind.Quark)]
    public void TheBurstOfASpheroidOrAQuarkItKillsNeverShowsPoints(EnemyKind enemyKind)
    {
        var playField = CreateFieldWithEvilOtto();
        AddEnemy(playField, enemyKind);
        playField.Update(OneTick);
        var scoreBurst = Assert.Single(playField.PlayfieldEntities.ScoreBursts);

        for (var tick = 0; tick < 300 && scoreBurst.IsAlive(); tick++)
        {
            scoreBurst.Update(OneTick, playField);
            Assert.False(scoreBurst.IsVisible);
        }

        Assert.False(scoreBurst.IsAlive());
    }

    [Fact]
    public void KillingTheLastRobotWinsTheWave()
    {
        var playField = CreateFieldWithEvilOtto();
        AddEnemy(playField, EnemyKind.Tank);
        Assert.False(playField.IsWaveCleared());

        playField.Update(OneTick);

        Assert.True(playField.IsWaveCleared());
    }

    private static IEntity AddEnemy(PlayField playField, EnemyKind enemyKind)
    {
        AddEnemyByKind[enemyKind](playField.PlayfieldEntities, playField.EntityParams);
        return playField.PlayfieldEntities.GetEntities(enemyKind).GetEntitiesLastFirst().First();
    }

    private static PlayField CreateFieldWithEvilOtto()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        playField.PlayfieldEntities.EvilOttos.Add(new EvilOtto(playField.EntityParams, Spot, playField.Player));
        return playField;
    }
}
