using Microsoft.Xna.Framework;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Robotron2084.States.ScoreEntry;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     Only a one-player EXTENDED game ends with the stretcher, and only when the last life is lost. Once the stretcher
///     has gone, the game is over as it is for any other game.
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

    [Theory]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void LosingTheLastLifeOfATwoPlayerExtendedGameDoesNotBringTheStretcher(GameMode gameMode)
    {
        var gameStateManager = LoseALife(gameMode, GameStyle.Extended, 1);

        Assert.IsNotType<LastLifeLostState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void TheGameIsOverOnceTheStretcherHasCarriedTheDeadPlayerOff()
    {
        var gameStateManager = LoseALife(GameMode.OnePlayer, GameStyle.Extended, 1);
        var lastLifeLostState = Assert.IsType<LastLifeLostState>(gameStateManager.CurrentGameState);

        for (var tick = 0; tick < TicksEnough && gameStateManager.CurrentGameState == lastLifeLostState; tick++)
        {
            Assert.False(lastLifeLostState.Sequence.IsOver);
            gameStateManager.Update(new GameTime());
        }

        Assert.True(lastLifeLostState.Sequence.IsOver);
        Assert.IsType<GameOverState>(gameStateManager.CurrentGameState);
    }

    /// <summary>Starts a game, kills the first player at once and lets the game see it.</summary>
    /// <param name="gameMode">How many play, and how.</param>
    /// <param name="gameStyle">CLASSIC or EXTENDED.</param>
    /// <param name="turnsPerPlayer">How many lives each player starts with.</param>
    private static GameStateManager LoseALife(GameMode gameMode, GameStyle gameStyle, int turnsPerPlayer)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        gameSettings.TurnsPerPlayer = turnsPerPlayer;
        var gameSession = GameSession.CreateNewGame(gameMode, new FakeInputSource(), new FakeInputSource(), gameSettings: gameSettings);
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
