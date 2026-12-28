using Microsoft.Xna.Framework;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Models;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>The game the machine plays by itself: one player in CLASSIC, and two together in EXTENDED (port only, notes §187).</summary>
public sealed class AttractStateTests
{
    [Fact]
    public void TheDemo_IsClassicWithOnePlayer_ThenExtendedWithTwoOnAWaveWithDoors()
    {
        var gameStateParams = TestGameStateParams.Create();

        var firstPlayField = new AttractState(gameStateParams).GetPlayField();
        var secondPlayField = new AttractState(gameStateParams).GetPlayField();

        Assert.Single(firstPlayField.Players);
        Assert.Equal(0, firstPlayField.WaveParams.Openings);
        Assert.Equal(2, secondPlayField.Players.Count);
        Assert.True(secondPlayField.WaveParams.Openings > 0);
    }

    [Fact]
    public void AGamePlayedInBetween_DoesNotStartTheTurnsAgain()
    {
        var gameStateParams = TestGameStateParams.Create();
        _ = new AttractState(gameStateParams);

        var gameSession = GameSession.CreateNewGame(new FakeInputSource(), 1);
        var gameStateParamsAfterGame = GameStateParams.CreateFrom(gameSession, gameStateParams, new FakeInputSource());

        Assert.Equal(GameMode.TwoPlayerSimultaneous, new AttractState(gameStateParamsAfterGame).GetGameSession().GameMode);
    }

    [Fact]
    public void ADemoGameWithAPlayerWhoIsNotADemoPlayer_Throws()
    {
        var gameStateParams = TestGameStateParams.Create();
        var gameSession = GameSession.CreateNewGame(GameMode.TwoPlayerSimultaneous, new DemoPlayerInputSource(new Random(1)), new FakeInputSource());

        Assert.Throws<ArgumentException>(() => new AttractState(gameStateParams, gameSession));
    }

    [Fact]
    public void TwoPlayers_WithOneOutOfLives_TheOtherPlaysOn()
    {
        var attractState = CreateTwoPlayerAttractState();
        var gameStateManager = new GameStateManager(attractState);
        TakeOutOfGame(attractState, 0);

        attractState.Update(new GameTime(), gameStateManager);

        Assert.Same(attractState, gameStateManager.CurrentGameState);
        Assert.Equal(2, attractState.GetGameSession().GetCurrent().Number);
    }

    [Fact]
    public void TwoPlayers_BothDeadWithLivesLeft_StayOnTheSamePlayfield()
    {
        var attractState = CreateTwoPlayerAttractState();
        var gameStateManager = new GameStateManager(attractState);
        var playField = attractState.GetPlayField();
        foreach (var player in playField.Players)
            player.TakeOutOfPlay();

        attractState.Update(new GameTime(), gameStateManager);

        Assert.Same(attractState, gameStateManager.CurrentGameState);
        Assert.Same(playField, attractState.GetPlayField());
    }

    [Fact]
    public void TwoPlayers_BothOutOfLives_GoOnToTheHighScoreTables()
    {
        var attractState = CreateTwoPlayerAttractState();
        var gameStateManager = new GameStateManager(attractState);
        TakeOutOfGame(attractState, 0);
        TakeOutOfGame(attractState, 1);

        attractState.Update(new GameTime(), gameStateManager);

        Assert.IsType<HighScoreTableState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void TwoPlayers_ClearingAWave_BothGoOnToTheNext()
    {
        var gameStateParams = TestGameStateParams.Create();
        gameStateParams.DemoGameFactory.Create();
        var demoGameSession = gameStateParams.DemoGameFactory.Create();
        var wave = demoGameSession.GetCurrent().Wave;
        demoGameSession.GetCurrent().SavedWaveParams = new WaveParams(wave); // nobody left to kill
        var attractState = new AttractState(gameStateParams, demoGameSession);
        var gameStateManager = new GameStateManager(attractState);

        attractState.Update(new GameTime(), gameStateManager);

        Assert.True(Assert.IsType<WaveClearState>(gameStateManager.CurrentGameState).IsAttractMode);
        Assert.All(demoGameSession.PlayerSlots, playerSlot => Assert.Equal(wave + 1, playerSlot.Wave));
    }

    /// <summary>Makes the demo with two players together, which is the second a factory makes.</summary>
    private static AttractState CreateTwoPlayerAttractState()
    {
        var gameStateParams = TestGameStateParams.Create();
        gameStateParams.DemoGameFactory.Create();
        return new AttractState(gameStateParams);
    }

    /// <summary>Takes a player's last life, and has them finish dying.</summary>
    private static void TakeOutOfGame(AttractState attractState, int playerIndex)
    {
        attractState.GetGameSession().PlayerSlots[playerIndex].LivesCounter.SetLives(0);
        attractState.GetPlayField().Players[playerIndex].TakeOutOfPlay();
    }
}
