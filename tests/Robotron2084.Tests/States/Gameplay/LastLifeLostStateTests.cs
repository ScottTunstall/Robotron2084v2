using Microsoft.Xna.Framework;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Robotron2084.States.ScoreEntry;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     In an EXTENDED game played one player at a time, a player who loses their last life is carried off on the
///     stretcher, whoever they are. Once the stretcher has gone, the game goes on as after any player's last life: it is
///     over if no one has a life left, and otherwise the other player takes their turn.
/// </summary>
public sealed class LastLifeLostStateTests
{
    /// <summary>More ticks than the whole sequence takes.</summary>
    private const int TicksEnough = 3000;

    [Fact]
    public void LosingTheLastLifeOfAOnePlayerExtendedGameBringsTheStretcher()
    {
        var gameStateManager = LoseALife(GameMode.OnePlayer, GameStyle.Extended, 1);

        Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void LosingALifeThatIsNotTheLastDoesNotBringTheStretcher()
    {
        var gameStateManager = LoseALife(GameMode.OnePlayer, GameStyle.Extended, 3);

        Assert.IsType<PlayingState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void LosingTheLastLifeOfAClassicGameDoesNotBringTheStretcher()
    {
        var gameStateManager = LoseALife(GameMode.OnePlayer, GameStyle.Classic, 1);

        Assert.IsType<PlayingState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void LosingTheLastLivesOfATwoPlayerSimultaneousExtendedGameDoesNotBringTheStretcher()
    {
        var gameStateManager = LoseALife(GameMode.TwoPlayerSimultaneous, GameStyle.Extended, 1);

        Assert.IsNotType<LastLifeLostState>(gameStateManager.CurrentGameState);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void APlayerLosingTheirLastLifeInATwoPlayerExtendedGameTakenInTurns_WhileTheOtherHasLivesLeft_BringsTheStretcher(
        int playerNumber)
    {
        var gameStateManager = LoseALife(GameMode.TwoPlayerAlternate, GameStyle.Extended, 1, gameSession => PlayAs(gameSession, playerNumber));

        Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void OnceTheStretcherHasGone_APlayerOutWhileTheOtherHasLivesLeft_IsShownOut_AndTheOtherTakesTheirTurn(int playerNumber,
        int otherPlayerNumber)
    {
        GameSession? playedGameSession = null;
        var gameStateManager = LoseALife(GameMode.TwoPlayerAlternate, GameStyle.Extended, 1, gameSession =>
        {
            PlayAs(gameSession, playerNumber);
            playedGameSession = gameSession;
        });
        var lastLifeLostState = Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);

        RunUntilTheStretcherHasGone(gameStateManager, lastLifeLostState);

        var playingState = Assert.IsType<PlayingState>(gameStateManager.CurrentGameState);
        Assert.Equal(playerNumber, playingState.ShowingPlayerOutNumber);
        Assert.Equal(otherPlayerNumber, playedGameSession!.GetCurrent().Number);
        Assert.True(playingState.GetPlayField().Player.IsAlive());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LosingTheLastLifeOfATwoPlayerExtendedGameTakenInTurnsBringsTheStretcher_ThenTheGameIsOver(int lastPlayerNumber)
    {
        var gameStateManager = LoseALife(GameMode.TwoPlayerAlternate, GameStyle.Extended, 1, gameSession =>
        {
            gameSession.PlayerSlots[2 - lastPlayerNumber].LivesCounter.LoseLife();
            gameSession.SwitchToPlayerWithLives();
        });
        var lastLifeLostState = Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);

        RunUntilTheStretcherHasGone(gameStateManager, lastLifeLostState);

        Assert.IsType<GameOverState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void LosingTheLastLifeOfATwoPlayerClassicGameTakenInTurnsDoesNotBringTheStretcher()
    {
        var gameStateManager = LoseALife(GameMode.TwoPlayerAlternate, GameStyle.Classic, 1, gameSession =>
        {
            gameSession.PlayerSlots[1].LivesCounter.LoseLife();
            gameSession.SwitchToPlayerWithLives();
        });

        Assert.IsNotType<LastLifeLostState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void TheGameIsOverOnceTheStretcherHasCarriedTheDeadPlayerOff()
    {
        var gameStateManager = LoseALife(GameMode.OnePlayer, GameStyle.Extended, 1);
        var lastLifeLostState = Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);

        RunUntilTheStretcherHasGone(gameStateManager, lastLifeLostState);

        Assert.IsType<GameOverState>(gameStateManager.CurrentGameState);
    }

    /// <summary>Makes it a player's turn, the first time round, so the game starts with them on the field.</summary>
    private static void PlayAs(GameSession gameSession, int playerNumber)
    {
        while (gameSession.GetCurrent().Number != playerNumber)
            gameSession.SwitchToPlayerWithLives();
    }

    /// <summary>Runs the game until the stretcher has carried the dead player off and the game has moved on.</summary>
    private static void RunUntilTheStretcherHasGone(GameStateManager gameStateManager, LastLifeLostState lastLifeLostState)
    {
        for (var tick = 0; tick < TicksEnough && gameStateManager.CurrentGameState == lastLifeLostState; tick++)
        {
            Assert.False(lastLifeLostState.Sequence.IsOver);
            gameStateManager.Update(new GameTime());
        }

        Assert.True(lastLifeLostState.Sequence.IsOver);
    }

    /// <summary>Starts a game, kills whoever is on the field at once and lets the game see it.</summary>
    /// <param name="gameMode">How many play, and how.</param>
    /// <param name="gameStyle">CLASSIC or EXTENDED.</param>
    /// <param name="turnsPerPlayer">How many lives each player starts with.</param>
    /// <param name="beforePlay">Changes the game before the field is built, or null to leave it as it starts.</param>
    private static GameStateManager LoseALife(GameMode gameMode, GameStyle gameStyle, int turnsPerPlayer,
        Action<GameSession>? beforePlay = null)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        gameSettings.TurnsPerPlayer = turnsPerPlayer;
        var gameSession = GameSession.CreateNewGame(gameMode, new FakeInputSource(), new FakeInputSource(), gameSettings: gameSettings);
        beforePlay?.Invoke(gameSession);
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);
        var playField = playingState.GetPlayField();

        foreach (var player in playField.GetAlivePlayers())
        {
            playField.ApplyDeveloperInvincibility(false);
            playField.KillPlayer(player);
        }

        gameStateManager.Update(new GameTime());
        return gameStateManager;
    }
}
