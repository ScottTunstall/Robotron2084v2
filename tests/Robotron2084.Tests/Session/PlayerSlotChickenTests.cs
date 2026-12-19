using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Session;

/// <summary>
///     The player's flag that says they are a chicken: they left a family member alive at the end of a wave, or rescued none
///     of the family in it.
/// </summary>
public sealed class PlayerSlotChickenTests
{
    [Fact]
    public void AChicken_StaysAChicken_UntilTheyLeaveNoOneAliveOnTheField()
    {
        var playerSlot = CreatePlayerSlot();

        playerSlot.RecordWaveCleared(true);
        playerSlot.RecordWaveCleared(true);
        Assert.True(playerSlot.IsChicken);

        playerSlot.RecordWaveCleared(false);
        Assert.False(playerSlot.IsChicken);
    }

    [Fact]
    public void APlayerStartsTheirFirstWaveNotAChicken()
    {
        Assert.False(CreatePlayerSlot().IsChicken);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, true)]
    [InlineData(true, false, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, true)]
    public void AChickenLeftSomeoneAlive_OrRescuedNoneOfAFamily(bool hadFamily, bool isAnyRescued, bool isLeftAlive,
        bool expectedIsChicken)
    {
        var playerSlot = CreatePlayerSlot();

        playerSlot.RecordFamilyOnField(hadFamily, isAnyRescued);
        playerSlot.RecordWaveCleared(isLeftAlive);

        Assert.Equal(expectedIsChicken, playerSlot.IsChicken);
    }

    [Fact]
    public void ARescueInTheLastWave_DoesNotCountInThisOne()
    {
        var playerSlot = CreatePlayerSlot();
        playerSlot.RecordFamilyOnField(true, true);
        playerSlot.RecordWaveCleared(false);

        playerSlot.RecordFamilyOnField(true, false);
        playerSlot.RecordWaveCleared(false);

        Assert.True(playerSlot.IsChicken);
    }

    private static PlayerSlot CreatePlayerSlot()
    {
        return new PlayerSlot(1, new FakeInputSource(), new LivesCounter(3), 1, new ScoreBoard(0));
    }
}
