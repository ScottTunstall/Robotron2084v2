using Robotron2084.Session;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Session.Models;

/// <summary>A player's statistics are brought up to date each time they clear a wave, and can be changed (port only).</summary>
public sealed class PlayerStatisticsTests
{
    private const int FamilyCount = 4;

    private readonly PlayerSlot _playerSlot = new(1, new FakeInputSource(), new LivesCounter(3), 1, new ScoreBoard(0));

    [Fact]
    public void ANewGame_StartsWithEveryCountAt0()
    {
        AssertStatistics(0, 0, 0);
    }

    [Fact]
    public void RescuingEveryone_IsCounted_InTotalAndInARow()
    {
        ClearWave(FamilyCount);
        ClearWave(FamilyCount);

        AssertStatistics(2, 2, 0);
    }

    [Theory]
    [InlineData(0, false, 1)]
    [InlineData(FamilyCount - 1, true, 1)]
    [InlineData(FamilyCount - 1, false, 0)]
    public void MissingAnyone_EndsTheRun_ButNotTheTotal_AndAChickenIsCounted(int rescuedCount, bool isLeftAlive, int expectedTimesChicken)
    {
        ClearWave(FamilyCount);

        ClearWave(rescuedCount, isLeftAlive: isLeftAlive);

        AssertStatistics(1, 0, expectedTimesChicken);
        ClearWave(FamilyCount);
        AssertStatistics(2, 1, expectedTimesChicken);
    }

    [Fact]
    public void AFamilyRescuedOverTwoLives_IsStillTheWholeFamily()
    {
        _playerSlot.RecordFamilyOnField(FamilyCount, 1);

        ClearWave(FamilyCount - 1, FamilyCount - 1);

        AssertStatistics(1, 1, 0);
    }

    [Fact]
    public void AFamilyMemberLostOnAnEarlierLife_IsMissed()
    {
        _playerSlot.RecordFamilyOnField(FamilyCount, 1);

        ClearWave(FamilyCount - 2, FamilyCount - 2);

        AssertStatistics(0, 0, 0);
    }

    [Fact]
    public void AWaveWithNoFamily_IsNotARescue()
    {
        ClearWave(0, 0);

        AssertStatistics(0, 0, 0);
    }

    /// <summary>Plays the last life of a wave.</summary>
    private void ClearWave(int rescuedCount, int familyCount = FamilyCount, bool isLeftAlive = false)
    {
        _playerSlot.RecordFamilyOnField(familyCount, rescuedCount);
        _playerSlot.RecordWaveCleared(isLeftAlive);
    }

    private void AssertStatistics(int wholeFamilyRescues, int inARow, int timesChicken)
    {
        Assert.Equal(wholeFamilyRescues, _playerSlot.Statistics.WholeFamilyRescues);
        Assert.Equal(inARow, _playerSlot.Statistics.WholeFamilyRescuesInARow);
        Assert.Equal(timesChicken, _playerSlot.Statistics.TimesChicken);
    }
}
