using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Events;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Hulks;

/// <summary>The hulks, which work out for themselves which family members they stomp.</summary>
public sealed class HulkListTests
{
    [Fact]
    public void GetFamilyMembersStomped_GivesEachFamilyMemberAHulkStandsOn_HulkByHulk()
    {
        var firstHulk = CreateHulk(new IntVector2(500, 100));
        var secondHulk = CreateHulk(new IntVector2(100, 100));
        var familyMemberUnderSecondHulk = CreateFamilyMember(new IntVector2(100, 100));
        var familyMemberUnderFirstHulk = CreateFamilyMember(new IntVector2(500, 100));
        var familyMemberAway = CreateFamilyMember(new IntVector2(300, 400));
        HulkList hulks = [firstHulk, secondHulk];
        FamilyList familyList = [familyMemberUnderSecondHulk, familyMemberUnderFirstHulk, familyMemberAway];

        var results = hulks.GetFamilyMembersStomped(familyList, new FakeRobotFreeze(false)).ToArray();

        Assert.Equal(2, results.Length);
        Assert.Same(firstHulk, results[0].Hulk);
        Assert.Same(familyMemberUnderFirstHulk, results[0].FamilyMember);
        Assert.Same(secondHulk, results[1].Hulk);
        Assert.Same(familyMemberUnderSecondHulk, results[1].FamilyMember);
    }

    [Fact]
    public void GetFamilyMembersStomped_FindsNothing_WhileTheRobotsAreHeldStill()
    {
        HulkList hulks = [CreateHulk(new IntVector2(100, 100))];
        FamilyList familyList = [CreateFamilyMember(new IntVector2(100, 100))];

        Assert.Empty(hulks.GetFamilyMembersStomped(familyList, new FakeRobotFreeze(true)));
    }

    [Fact]
    public void GetFamilyMembersStomped_LeavesAFamilyMemberInABrainsHoldAlone()
    {
        HulkList hulks = [CreateHulk(new IntVector2(100, 100))];
        var heldFamilyMember = CreateFamilyMember(new IntVector2(100, 100));
        heldFamilyMember.BeginReprogramming();
        FamilyList familyList = [heldFamilyMember];

        Assert.Empty(hulks.GetFamilyMembersStomped(familyList, new FakeRobotFreeze(false)));
    }

    [Fact]
    public void AFamilyMemberTwoHulksStandOn_IsStompedOnce_ByTheFirstHulk_WhenEachStompIsDoneBeforeTheNext()
    {
        var firstHulk = CreateHulk(new IntVector2(100, 100));
        var secondHulk = CreateHulk(new IntVector2(102, 100));
        var familyMember = CreateFamilyMember(new IntVector2(100, 100));
        HulkList hulks = [firstHulk, secondHulk];
        FamilyList familyList = [familyMember];

        var stompers = new List<Hulk>();
        foreach (var result in hulks.GetFamilyMembersStomped(familyList, new FakeRobotFreeze(false)))
        {
            stompers.Add(result.Hulk);
            result.FamilyMember.Kill(); // what the field does in response
        }

        Assert.Equal([firstHulk], stompers);
    }

    [Fact]
    public void GetElectrodeHits_GivesEachHulkOnAStandingElectrode_HulkByHulk()
    {
        var firstHulk = CreateHulk(new IntVector2(400, 100));
        var secondHulk = CreateHulk(new IntVector2(100, 100));
        var hulkAway = CreateHulk(new IntVector2(700, 400));
        var electrodeUnderSecondHulk = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100));
        var electrodeUnderFirstHulk = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(400, 100));
        HulkList hulks = [firstHulk, secondHulk, hulkAway];

        var hits = hulks.GetElectrodeHits([electrodeUnderSecondHulk, electrodeUnderFirstHulk]).ToArray();

        Assert.Equal(2, hits.Length);
        Assert.Same(firstHulk, hits[0].Hulk);
        Assert.Same(electrodeUnderFirstHulk, hits[0].Electrode);
        Assert.Same(secondHulk, hits[1].Hulk);
        Assert.Same(electrodeUnderSecondHulk, hits[1].Electrode);
    }

    private static Hulk CreateHulk(IntVector2 position)
    {
        return new Hulk(TestEntityParams.Create(new Random(1)), position, 2, () => position);
    }

    private static FamilyMember CreateFamilyMember(IntVector2 position)
    {
        return new FamilyMember(TestEntityParams.Create(new Random(4)), position, FamilyMemberKind.Mommy);
    }
}
