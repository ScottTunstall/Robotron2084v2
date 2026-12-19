using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>What belongs to one player alone: their lasers, their rescues, their score and their coming back.</summary>
public sealed class PlayerStateTests
{
    private const int ExtraLifeEveryPoints = 20_000;

    private static readonly IntVector2 StartPosition = new(300, 200);

    [Fact]
    public void AScoreThatEarnsOne_GivesThePlayerASpareLife()
    {
        var playerState = CreatePlayerState(ExtraLifeEveryPoints - 100);

        playerState.AwardScore(50);
        Assert.Equal(3, playerState.Player.Lives);

        playerState.AwardScore(50);
        Assert.Equal(4, playerState.Player.Lives);
    }

    [Fact]
    public void APlayerCanHaveOnlyThreeLasersInFlight()
    {
        var playerState = CreatePlayerState();
        for (var i = 0; i < LaserSlots.Capacity; i++)
            Assert.True(playerState.TryFireLaser(StartPosition, Direction8.Up));

        Assert.False(playerState.TryFireLaser(StartPosition, Direction8.Up));
    }

    [Fact]
    public void ADeadPlayerComesBackToTheirStartPointAfterAWait_WithNoRescuesThisLife()
    {
        var playerState = CreatePlayerState();
        playerState.CountRescuedFamilyMembers();
        playerState.Player.TakeOutOfPlay();

        // The wait starts on the first call and then has all its ticks to run.
        for (var tick = 0; tick < PlayerTuning.RejoinDelayTicks; tick++)
            playerState.BringBackWhenDue(false, true);

        Assert.True(playerState.Player.IsDead());
        Assert.Equal(1, playerState.RescuesThisLife);

        playerState.BringBackWhenDue(false, true);
        Assert.True(playerState.Player.IsAlive());
        Assert.Equal(StartPosition, playerState.Player.Position);
        Assert.Equal(0, playerState.RescuesThisLife);
        Assert.True(playerState.HasRescuedFamilyMember);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APlayerWhoComesBack_IsProtectedOnlyWhenTheOtherPlayerIsOnThePlayfield(bool isOtherPlayerOnPlayfield)
    {
        var playerState = CreatePlayerState();
        playerState.Player.TakeOutOfPlay();

        for (var tick = 0; tick <= PlayerTuning.RejoinDelayTicks; tick++)
            playerState.BringBackWhenDue(false, isOtherPlayerOnPlayfield);

        Assert.True(playerState.Player.IsAlive());
        Assert.Equal(isOtherPlayerOnPlayfield, playerState.Player.IsInvincible());
    }

    [Fact]
    public void APlayerABrainTook_StaysOffWhileTheirProgIsLoose_ThenComesBackWithNoWait()
    {
        var playerState = CreatePlayerState();
        playerState.Player.TakeOutOfPlay();
        playerState.RecordTakenByBrain();

        for (var tick = 0; tick < PlayerTuning.RejoinDelayTicks * 2; tick++)
            playerState.BringBackWhenDue(true, true);

        Assert.True(playerState.Player.IsDead());

        playerState.BringBackWhenDue(false, true);
        Assert.True(playerState.Player.IsAlive());
    }

    [Fact]
    public void APlayerWithNoLivesLeft_DoesNotComeBack()
    {
        var playerState = CreatePlayerState(lives: 0);
        playerState.Player.TakeOutOfPlay();

        for (var tick = 0; tick < PlayerTuning.RejoinDelayTicks * 2; tick++)
            playerState.BringBackWhenDue(false, true);

        Assert.True(playerState.Player.IsDead());
    }

    private static PlayerState CreatePlayerState(int score = 0, int lives = 3)
    {
        var entityParams = TestEntityParams.Create(new Random(1));
        var livesCounter = new LivesCounter(lives);
        var player = new Player(entityParams, StartPosition, livesCounter) { InvincibleForTesting = false };
        return new PlayerState(player, new PlayerStateParams(new FakeInputSource(), livesCounter, new ScoreBoard(score, ExtraLifeEveryPoints)), new LaserSlots(entityParams),
            StartPosition);
    }
}
