using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Models;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Collections;

/// <summary>The brains, and what the field asks of them as a group, collisions included.</summary>
public sealed class BrainListTests
{
    private static readonly GameTime OneTickGameTime = new(TimeSpan.Zero, TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));

    private static readonly Rectangle PlayfieldBounds = new(0, 0, 1000, 1000);

    [Fact]
    public void GetDeadBrainsHoldingVictim_ListsOnlyBrainsKilledWhileReprogramming()
    {
        var deadReprogrammingBrain = CreateBrain(new IntVector2(100, 100));
        deadReprogrammingBrain.BeginReprogramming(CreateFamilyMember(new IntVector2(100, 100)), PlayfieldBounds);
        deadReprogrammingBrain.Kill();
        var deadBrain = CreateBrain(new IntVector2(300, 100));
        deadBrain.Kill();
        var aliveReprogrammingBrain = CreateBrain(new IntVector2(500, 100));
        aliveReprogrammingBrain.BeginReprogramming(CreateFamilyMember(new IntVector2(500, 100)), PlayfieldBounds);
        BrainList brains = [deadReprogrammingBrain, deadBrain, aliveReprogrammingBrain];

        Assert.Equal([deadReprogrammingBrain], brains.GetDeadBrainsHoldingVictim());
    }

    [Fact]
    public void GetVictimsLost_GivesEachBrainKilledWhileReprogramming()
    {
        var deadReprogrammingBrain = CreateBrain(new IntVector2(100, 100));
        deadReprogrammingBrain.BeginReprogramming(CreateFamilyMember(new IntVector2(100, 100)), PlayfieldBounds);
        deadReprogrammingBrain.Kill();
        var deadBrain = CreateBrain(new IntVector2(300, 100));
        deadBrain.Kill();
        BrainList brains = [deadReprogrammingBrain, deadBrain];

        Assert.Same(deadReprogrammingBrain, Assert.Single(brains.GetVictimsLost()).Brain);
    }

    [Fact]
    public void RetargetAll_GivesEachBrainThePlaceOfTheFamilyMemberNearestIt()
    {
        var mikeyFamilyMember = CreateFamilyMember(new IntVector2(100, 100), FamilyMemberKind.Mikey);
        var daddyFamilyMember = CreateFamilyMember(new IntVector2(500, 100), FamilyMemberKind.Daddy);
        FamilyList familyList = [mikeyFamilyMember, daddyFamilyMember];
        var brainNearMikey = CreateBrain(new IntVector2(120, 100), daddyFamilyMember.FamilySlot);
        var brainNearDaddy = CreateBrain(new IntVector2(480, 100), mikeyFamilyMember.FamilySlot);
        BrainList brains = [brainNearMikey, brainNearDaddy];

        brains.RetargetAll(familyList);

        Assert.Equal(mikeyFamilyMember.FamilySlot, brainNearMikey.TargetFamilySlot);
        Assert.Equal(daddyFamilyMember.FamilySlot, brainNearDaddy.TargetFamilySlot);
    }

    [Fact]
    public void GetCatches_PairsEachBrainInReachWithTheFamilyMemberItCanCatch()
    {
        var playField = new PlayFieldBuilder().Build();
        playField.SkipWaveStart();
        var inner = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 familyMemberSpot = new(inner.X + 200, inner.Y + 200);
        var familyMember = CreateFamilyMember(familyMemberSpot);
        playField.PlayfieldEntities.FamilyList.Add(familyMember);
        var nearBrain = CreateBrain(familyMemberSpot, familyMember.FamilySlot);
        var farBrain = CreateBrain(familyMemberSpot + new IntVector2(300, 0), familyMember.FamilySlot);
        BrainList brains = [nearBrain, farBrain];

        // A brain picks the family member it chases on its beat.
        for (var tick = 0; tick < 200 && (nearBrain.TargetFamilyMember is null || farBrain.TargetFamilyMember is null); tick++)
        {
            nearBrain.Update(OneTickGameTime, playField);
            farBrain.Update(OneTickGameTime, playField);
        }

        var catchResult = Assert.Single(brains.GetCatches(new FakeRobotFreeze(false)));
        Assert.Same(nearBrain, catchResult.Brain);
        Assert.Same(familyMember, catchResult.FamilyMember);
        Assert.Empty(brains.GetCatches(new FakeRobotFreeze(true)));
    }

    private static Brain CreateBrain(IntVector2 position, int targetFamilySlot = FamilyList.FirstSlot)
    {
        return new Brain(TestEntityParams.Create(new Random(5)), position, new BrainWaveParams(0, 40), targetFamilySlot);
    }

    private static FamilyMember CreateFamilyMember(IntVector2 position, FamilyMemberKind kind = FamilyMemberKind.Mommy)
    {
        return new FamilyMember(TestEntityParams.Create(new Random(4)), position, kind);
    }
}
