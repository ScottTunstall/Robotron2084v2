using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Events;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Entities;

/// <summary>
///     The rules each entity keeps for itself, which used to sit in the playfield: whether a family member can be got hold of,
///     where a tank or a quark may stand, how a list counts its living, and how the strip clip is made.
/// </summary>
public sealed class EntityOwnRulesTests
{
    [Fact]
    public void AFamilyMemberIsGraspable_OnlyWhileAliveAndNotInABrainsHold()
    {
        var familyMember = new FamilyMember(TestEntityParams.Create(new Random(1)), new IntVector2(100, 100), FamilyMemberKind.Mommy);
        Assert.True(familyMember.IsGraspable());

        familyMember.BeginReprogramming();
        Assert.False(familyMember.IsGraspable());

        var killedFamilyMember = new FamilyMember(TestEntityParams.Create(new Random(2)), new IntVector2(100, 100), FamilyMemberKind.Daddy);
        killedFamilyMember.Kill();
        Assert.False(killedFamilyMember.IsGraspable());
    }

    [Fact]
    public void AnEntityListCountsItsLiving_UntilTheDeadArePruned()
    {
        var list = new ElectrodeList
        {
            new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10)),
            new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(50, 10))
        };
        Assert.Equal(2, list.Count(entity => !entity.IsDead()));

        // A shrivelling electrode is dying, not dead, so it still counts.
        list[0].Kill();
        Assert.Equal(2, list.Count(entity => !entity.IsDead()));
    }

    [Fact]
    public void AnEntityListCountsOnlyTheAlive_SoADyingOneIsAlreadyOffTheCount()
    {
        var list = new ElectrodeList
        {
            new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10)),
            new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(50, 10))
        };
        Assert.Equal(2, list.CountAlive());

        list[0].Kill(); // an electrode shrivels: dying, not yet dead

        Assert.Equal(1, list.CountAlive());
    }

    [Fact]
    public void AQuarkStarts2RowsBelowTheTopWall_Or15AboveTheBottom()
    {
        var bounds = new Rectangle(20, 30, 400, 300);
        // ROM $4B48 to $4B5A: row $1A or $DC, where the field starts at $18 and the bottom wall is $EB, and up to 126 of the 137 columns.
        var top = bounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(2);
        var bottom = bounds.Bottom - ScreenSize.ToPortPixelsFromArcadePixels(15);
        var random = new Random(5);
        var spawnPlacement = new SpawnPlacement(random, bounds, []);
        var sawTop = false;
        var sawBottom = false;

        for (var i = 0; i < 100; i++)
        {
            var start = Quark.GetStartPosition(bounds, spawnPlacement, random);
            Assert.InRange(start.X, bounds.X, bounds.Right - ScreenSize.ToPortPixelsFromColumns(11));
            Assert.True(start.Y == top || start.Y == bottom, $"a quark started at row {start.Y}");
            sawTop |= start.Y == top;
            sawBottom |= start.Y == bottom;
        }

        Assert.True(sawTop && sawBottom);
    }

    [Fact]
    public void ATanksSpot_IsMovedSoItsWholeBoxIsInsideThePlayfield()
    {
        var bounds = new Rectangle(20, 30, 400, 300);
        var width = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TankCollisionSize.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TankCollisionSize.Height);

        Assert.Equal(new IntVector2(20, 30), Tank.GetPositionInside(bounds, new IntVector2(0, 0)));
        Assert.Equal(new IntVector2(bounds.Right - width, bounds.Bottom - height),
            Tank.GetPositionInside(bounds, new IntVector2(900, 900)));
        Assert.Equal(new IntVector2(100, 100), Tank.GetPositionInside(bounds, new IntVector2(100, 100)));
    }

    [Fact]
    public void DistancesBetweenTwoPoints_InPixelsAndInColumnsAndRows()
    {
        var from = new IntVector2(10, 10);
        var to = new IntVector2(10 + ScreenSize.ToPortPixelsFromColumns(3),
            10 - ScreenSize.ToPortPixelsFromArcadePixels(5));

        Assert.Equal(ScreenSize.ToPortPixelsFromColumns(3) + ScreenSize.ToPortPixelsFromArcadePixels(5),
            from.GetManhattanDistance(to));
        Assert.Equal(3 + 5, ScreenSize.ToColumnAndRowDistance(from, to));
    }

    [Fact]
    public void TheDemosPlayerChasesEveryKind_ExceptTheElectrodesTheShotsItDodgesAndTheEvilOtto()
    {
        var notChased = EnemyKinds.All.Where(kind => !kind.IsChasedByDemoPlayer).Select(kind => kind.Kind).ToArray();

        Assert.Equal([EnemyKind.Electrode, EnemyKind.Spark, EnemyKind.TankShell, EnemyKind.EvilOtto, EnemyKind.IndestructibleElectrode], notChased);
    }

    [Fact]
    public void TheLifeQuestions_AnswerForAnyEntity_FromItsLifeState()
    {
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10));
        Assert.True(electrode.IsAlive());
        Assert.False(electrode.IsDying());
        Assert.False(electrode.IsDead());

        electrode.Kill();
        Assert.False(electrode.IsAlive());
        Assert.True(electrode.IsDying());
        Assert.False(electrode.IsDead());

        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), new IntVector2(50, 50), 15);
        grunt.Kill();
        Assert.True(grunt.IsDead());
        Assert.False(grunt.IsAlive());
    }

    [Fact]
    public void TheStripClip_IsThePlayfieldInArcadePixels()
    {
        var bounds = new Rectangle(20, 30, 400, 300);

        var clip = StripClip.CreateFromPortPixels(bounds);

        Assert.Equal(
            new StripClip(20 / ScreenSize.PortPixelsPerArcadePixel, 420 / ScreenSize.PortPixelsPerArcadePixel,
                30 / ScreenSize.PortPixelsPerArcadePixel, 330 / ScreenSize.PortPixelsPerArcadePixel), clip);
    }
}
