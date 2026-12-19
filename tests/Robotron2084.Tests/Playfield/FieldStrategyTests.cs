using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     The classes the playfield hands its jobs to: the wave spawn strategies, the collision checks, the contact
///     test, the family list and the lists of entities.
/// </summary>
public sealed class FieldStrategyTests
{
    [Fact]
    public void ACollisionCheck_OnlyReports_AndTheFieldResponds()
    {
        var playField = new PlayFieldBuilder().Build();
        var familyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), playField.Player.Position, FamilyMemberKind.Mommy);
        playField.PlayfieldEntities.FamilyList.Add(familyMember);

        var results = playField.PlayfieldEntities.FamilyList.GetRescues(playField.Players).ToArray();

        // The check found the rescue and changed nothing.
        var rescued = Assert.IsType<PlayerRescuedFamilyMemberResult>(Assert.Single(results));
        Assert.Same(familyMember, rescued.FamilyMember);
        Assert.True(familyMember.IsGraspable());
        Assert.Equal(0, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);

        // The field's response is what rescues them.
        new CollisionResponder(playField).Respond(rescued);
        Assert.False(familyMember.IsGraspable());
        Assert.Equal(1, playField.PlayfieldPlayers.FirstPlayerState.RescuesThisLife);
    }

    [Fact]
    public void EveryKindTheWaveBrings_HasItsOwnSpawner_AndEveryOtherKindHasNone()
    {
        foreach (var enemyKindRow in EnemyKinds.All)
            Assert.Equal(enemyKindRow.WaveCount is not null, enemyKindRow.Spawn is not null);

        var strategies = EnemyKinds.All.Where(enemyKindRow => enemyKindRow.Spawn is not null).Select(enemyKindRow => enemyKindRow.Spawn!.GetType())
            .ToArray();
        Assert.Equal(strategies.Length, strategies.Distinct().Count());
    }

    [Fact]
    public void TheBoxContactTest_SaysTwoThingsTouch_OnlyWhenTheirBoxesOverlap()
    {
        var boxContactTestStrategy = new BoxContactTestStrategy();
        var firstElectrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100));
        var overlappingElectrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100 + firstElectrode.GetBounds().Width / 2, 100));
        var apartElectrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100 + firstElectrode.GetBounds().Width, 100));

        Assert.True(boxContactTestStrategy.Touches(firstElectrode, overlappingElectrode));
        Assert.False(boxContactTestStrategy.Touches(firstElectrode, apartElectrode));
    }

    [Fact]
    public void TheFamilyList_GivesATieToTheLaterPlace()
    {
        var familyList = new FamilyList();
        familyList.Add(new FamilyMember(TestEntityParams.Create(new Random(1)), new IntVector2(100, 100), FamilyMemberKind.Mikey));
        familyList.Add(new FamilyMember(TestEntityParams.Create(new Random(2)), new IntVector2(100, 100), FamilyMemberKind.Daddy));

        Assert.Equal(FamilyList.FirstSlot + 1, familyList.GetNearestSlot(new IntVector2(100, 100)));
    }

    [Fact]
    public void TheFamilyList_HandsOutPlacesInOrder_AndFindsTheNearestFreeMember()
    {
        var familyList = new FamilyList();
        var mikeyFamilyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), new IntVector2(100, 100), FamilyMemberKind.Mikey);
        var mommyFamilyMember = new FamilyMember(TestEntityParams.Create(new Random(2)), new IntVector2(300, 100), FamilyMemberKind.Mommy);
        Assert.Equal(FamilyList.FirstSlot, familyList.GetNearestSlot(new IntVector2(0, 0)));
        Assert.Empty(familyList.GetOccupiedSlots());

        familyList.Add(mikeyFamilyMember);
        familyList.Add(mommyFamilyMember);

        Assert.Equal(FamilyList.FirstSlot, mikeyFamilyMember.FamilySlot);
        Assert.Equal(FamilyList.FirstSlot + 1, mommyFamilyMember.FamilySlot);
        Assert.Equal(mommyFamilyMember.FamilySlot, familyList.GetNearestSlot(new IntVector2(290, 100)));
        Assert.Equal(mommyFamilyMember, familyList.GetMemberInSlot(mommyFamilyMember.FamilySlot));
        Assert.Equal([mikeyFamilyMember.FamilySlot, mommyFamilyMember.FamilySlot], familyList.GetOccupiedSlots());

        // In a brain's hold she is off the list: her place reads empty, and the nearest is whoever is left.
        mommyFamilyMember.BeginReprogramming();
        Assert.Null(familyList.GetMemberInSlot(mommyFamilyMember.FamilySlot));
        Assert.Equal(mikeyFamilyMember.FamilySlot, familyList.GetNearestSlot(new IntVector2(290, 100)));
        Assert.True(familyList.AnyAvailable());

        mikeyFamilyMember.Kill();
        Assert.False(familyList.AnyAvailable());
    }

    [Fact]
    public void TheField_AnswersWithoutLettingCallersReachThroughIt()
    {
        var playField = new PlayFieldBuilder().Build();
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), new IntVector2(90, 90), 15);
        playField.PlayfieldEntities.Grunts.Add(grunt);

        Assert.Contains(grunt, playField.PlayfieldEntities.GetEntities(EnemyKind.Grunt));
        Assert.Equal(playField.Player.Position, playField.Player.Position);
        Assert.Equal(playField.PlayfieldWall.PlayfieldBounds, playField.GetPlayfieldBounds());
        Assert.True(playField.HitsWall(new Rectangle(playField.PlayfieldWall.GetOuterBounds().X, playField.PlayfieldWall.GetOuterBounds().Y, 4, 4)));
        Assert.False(playField.HitsWall(new Rectangle(playField.GetPlayfieldBounds().X + 40, playField.GetPlayfieldBounds().Y + 40,
            4, 4)));
        Assert.True(playField.IsPlayerAlive());
        Assert.False(playField.IsPlayerDead());
    }

    [Fact]
    public void ThePlayfieldsEntities_HaveAListForEveryKind_AndIgnoreHulksAndElectrodesWhenTheWaveIsWon()
    {
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        foreach (var kind in Enum.GetValues<EnemyKind>())
            Assert.NotNull(playfieldEntities.GetEntities(kind));

        playfieldEntities.Electrodes.Add(new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10)));
        playfieldEntities.Hulks.Add(
            new Hulk(TestEntityParams.Create(new Random(1)), new IntVector2(50, 50), 8, () => IntVector2.Zero));
        Assert.True(playfieldEntities.AreEnemiesWhoMustDieGone());

        playfieldEntities.Grunts.Add(new Grunt(TestEntityParams.Create(new Random(1)), new IntVector2(90, 90), 15));
        Assert.False(playfieldEntities.AreEnemiesWhoMustDieGone());
    }

    [Fact]
    public void TheLaserCheck_ReportsOneHitPerLaser_AsTheFieldKillsTheLaserBetweenReports()
    {
        var playField = new PlayFieldBuilder().Build();
        var bounds = playField.GetPlayfieldBounds();
        IntVector2 spot = new(bounds.X + 200, bounds.Y + 200);
        playField.PlayfieldEntities.Grunts.Add(new Grunt(TestEntityParams.Create(new Random(1)), spot, 15));
        playField.PlayfieldEntities.Grunts.Add(new Grunt(TestEntityParams.Create(new Random(1)), spot, 15));
        playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.Fire(spot, Direction8.Up);
        var collisionResponder = new CollisionResponder(playField);

        var hits = 0;
        foreach (var result in playField.PlayfieldPlayers.FirstPlayerState.LaserSlots.GetHits(EnemyKinds.GetInfo(EnemyKind.Grunt), playField.PlayfieldEntities))
        {
            hits++;
            collisionResponder.Respond(result);
        }

        // Two grunts stand under one laser, and the laser is spent on the first.
        Assert.Equal(1, hits);
        Assert.Equal(1, playField.PlayfieldEntities.Grunts.Count(grunt => grunt.IsAlive()));
    }
}
