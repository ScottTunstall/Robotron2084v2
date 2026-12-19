using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     A two-player simultaneous game (port only): both players are put on one field, it is nobody's turn, and a cleared
///     wave moves both players on.
/// </summary>
public sealed class PlayingStateSimultaneousTests
{
    [Fact]
    public void BothPlayersAreOnTheField_PlayerTwoAsPlayerTwo()
    {
        var playingState = CreateState(CreateSession());

        var players = playingState.GetPlayField().Players;

        Assert.Equal(2, players.Count);
        Assert.Equal(2, players[1].Number);
        Assert.All(players, player => Assert.True(player.IsAlive()));
    }

    [Fact]
    public void ATurnStart_ShowsNoPlayerMessage()
    {
        Assert.False(CreateState(CreateSession(), true).IsAnnouncingTurn());
    }

    [Fact]
    public void APlayerAlreadyOutOfLives_IsNotInPlayOnTheNewField()
    {
        var gameSession = CreateSession();
        var playerTwoLives = gameSession.PlayerSlots[1].LivesCounter;
        while (playerTwoLives.Lives > 0)
            playerTwoLives.LoseLife();

        var players = CreateState(gameSession).GetPlayField().Players;

        Assert.True(players[0].IsAlive());
        Assert.True(players[1].IsDead());
    }

    [Fact]
    public void APlayerOutOfTheGame_ShowsGameOverWhereTheirScoreIs_WhileThePlayerStillInShowsTheirScore()
    {
        var gameSession = CreateSession();
        var playerTwoLives = gameSession.PlayerSlots[1].LivesCounter;
        while (playerTwoLives.Lives > 0)
            playerTwoLives.LoseLife();

        var playingState = CreateState(gameSession);

        Assert.True(playingState.IsShowingGameOverInScore(2));
        Assert.False(playingState.IsShowingGameOverInScore(1));
    }

    [Fact]
    public void WhenBothPlayersAreIn_NeitherShowsGameOver()
    {
        var playingState = CreateState(CreateSession());

        Assert.False(playingState.IsShowingGameOverInScore(1));
        Assert.False(playingState.IsShowingGameOverInScore(2));
    }

    [Fact]
    public void ClearingAWave_MovesBothPlayersOnToTheNextWave()
    {
        var skipWaveInputSource = new SkipWaveInputSource();
        var gameSession = GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, skipWaveInputSource, new FakeInputSource());
        var playingState = CreateState(gameSession);
        var gameStateManager = new GameStateManager(playingState);

        // The skip-wave key must be seen up before it goes down.
        playingState.Update(new GameTime(), gameStateManager);
        skipWaveInputSource.IsSkipWaveHeld = true;
        playingState.Update(new GameTime(), gameStateManager);

        Assert.All(gameSession.PlayerSlots, playerSlot => Assert.Equal(2, playerSlot.Wave));
    }

    private static GameSession CreateSession()
    {
        return GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, new FakeInputSource(), new FakeInputSource());
    }

    private static PlayingState CreateState(GameSession gameSession, bool isStartOfTurn = false)
    {
        return new PlayingState(TestGameStateParams.Create(), gameSession, isStartOfTurn);
    }

    /// <summary>An input source whose skip-wave key the test presses and lets go.</summary>
    private sealed class SkipWaveInputSource : IPlayerInputSource
    {
        public bool IsSkipWaveHeld { get; set; }

        public PlayerInputState Poll()
        {
            return new PlayerInputState(IntVector2.Zero, IntVector2.Zero, false, IsSkipWaveHeld);
        }
    }
}
