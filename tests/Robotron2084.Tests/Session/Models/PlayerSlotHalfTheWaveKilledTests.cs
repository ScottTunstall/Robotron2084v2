using Robotron2084.Session;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Session.Models;

/// <summary>The player's slot says when half of the robots a wave started with are gone, over all the player's lives in it.</summary>
public sealed class PlayerSlotHalfTheWaveKilledTests
{
    private readonly PlayerSlot _playerSlot = new(1, new FakeInputSource(), new LivesCounter(3), 1, new ScoreBoard(0));

    [Theory]
    [InlineData(10, 6, false)]
    [InlineData(10, 5, true)]
    [InlineData(5, 3, false)]
    [InlineData(5, 2, true)]
    public void OnTheFirstLife_ItIsHalfOfThisField(int robotsAtStart, int robotsLeft, bool isHalfKilled)
    {
        Assert.Equal(isHalfKilled, _playerSlot.IsHalfTheWaveKilled(robotsAtStart, robotsLeft));
    }

    [Fact]
    public void OnLaterLives_ItIsHalfOfTheFirstLifesField()
    {
        _playerSlot.RecordRobotsOnField(10);
        _playerSlot.RecordRobotsOnField(20);

        Assert.True(_playerSlot.IsHalfTheWaveKilled(5, 5));
        Assert.False(_playerSlot.IsHalfTheWaveKilled(20, 6));
    }

    [Fact]
    public void TheNextWaveStartsAfresh()
    {
        _playerSlot.RecordRobotsOnField(10);
        _playerSlot.RecordWaveCleared(false);

        Assert.False(_playerSlot.IsHalfTheWaveKilled(5, 5));
    }
}
