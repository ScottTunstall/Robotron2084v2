using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Session;
using Xunit;

namespace Robotron2084.Tests.Entities.Collections;

/// <summary>The family, whose members work out which player rescues them.</summary>
public sealed class FamilyListTests
{
    [Fact]
    public void GetRescues_CreditsTheNearerOfTwoPlayersTouchingAFamilyMember()
    {
        var familyMember = CreateFamilyMember(new IntVector2(100, 100), new Random(1));
        var nearPlayer = CreatePlayer(new IntVector2(102, 100));
        var farPlayer = CreatePlayer(new IntVector2(106, 100));
        FamilyList familyList = [familyMember];

        var rescue = Assert.Single(familyList.GetRescues([farPlayer, nearPlayer]));

        Assert.Same(familyMember, rescue.FamilyMember);
        Assert.Same(nearPlayer, rescue.Player);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void GetRescues_PicksATiedPlayerByChance(int pickedIndex)
    {
        // The family member draws three numbers as it is made; the fourth breaks the tie.
        var familyMember = CreateFamilyMember(new IntVector2(100, 100), new ScriptedRandom(0, 0, 0, pickedIndex));
        var leftPlayer = CreatePlayer(new IntVector2(96, 100));
        var rightPlayer = CreatePlayer(new IntVector2(104, 100));
        PlayerList players = [leftPlayer, rightPlayer];
        FamilyList familyList = [familyMember];

        var rescue = Assert.Single(familyList.GetRescues(players));

        Assert.Same(players[pickedIndex], rescue.Player);
    }

    [Fact]
    public void GetRescues_LeavesOutAFamilyMemberInABrainsHold_AndAPlayerWhoIsNotAlive()
    {
        var heldFamilyMember = CreateFamilyMember(new IntVector2(100, 100), new Random(1));
        heldFamilyMember.BeginReprogramming();
        var familyMemberUnderDyingPlayer = CreateFamilyMember(new IntVector2(400, 100), new Random(2));
        var playerOnHeldFamilyMember = CreatePlayer(new IntVector2(100, 100));
        var dyingPlayer = CreatePlayer(new IntVector2(400, 100));
        dyingPlayer.StartDeathForTesting();
        FamilyList familyList = [heldFamilyMember, familyMemberUnderDyingPlayer];

        Assert.Empty(familyList.GetRescues([playerOnHeldFamilyMember, dyingPlayer]));
    }

    private static FamilyMember CreateFamilyMember(IntVector2 position, Random random)
    {
        return new FamilyMember(TestEntityParams.Create(random), position, FamilyMemberKind.Mommy);
    }

    private static Player CreatePlayer(IntVector2 position)
    {
        return new Player(TestEntityParams.Create(new Random(1)), position, new LivesCounter(3)) { InvincibleForTesting = false };
    }
}
