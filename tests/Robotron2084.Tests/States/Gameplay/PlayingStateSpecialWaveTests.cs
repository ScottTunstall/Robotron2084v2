using Microsoft.Xna.Framework;
using Robotron2084.Audio;
using Robotron2084.Core.Models;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Persistence;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>An EXTENDED game's special waves, the bonus rooms, have no penalty for leaving people behind (port only; notes §177).</summary>
[Collection("SoundFacade")]
public sealed class PlayingStateSpecialWaveTests
{
    private const int BonusRoomWave = 8;

    private readonly SkipWaveInputSource _skipWaveInputSource = new();

    [Theory]
    [InlineData(GameMode.OnePlayer, 20)]
    [InlineData(GameMode.TwoPlayerAlternate, 20)]
    [InlineData(GameMode.TwoPlayerSimultaneous, 40)]
    public void LeavingEveryoneBehind_MakesNobodyAChicken_AndTheNextWaveFollows(GameMode gameMode, int expectedFamilyCount)
    {
        var gameSession = CreateGame(GameStyle.Extended, gameMode);
        var playerSlot = gameSession.GetCurrent();
        playerSlot.Statistics.WholeFamilyRescuesInARow = 2;
        var lives = playerSlot.Lives;

        var playField = PlayWaveToItsEnd(gameSession);

        Assert.Equal(expectedFamilyCount, playField.FamilyCountAtStart);
        Assert.True(playField.PlayfieldEntities.FamilyList.AnyAlive());
        Assert.False(playerSlot.IsChicken);
        Assert.Equal(0, playerSlot.Statistics.TimesChicken);
        Assert.Equal(2, playerSlot.Statistics.WholeFamilyRescuesInARow);
        Assert.Equal(lives, playerSlot.Lives);
        Assert.Equal(BonusRoomWave + 1, playerSlot.Wave);
    }

    [Fact]
    public void WhatHappenedInTheRoom_IsNotCountedOnTheNextWave()
    {
        var gameSession = CreateGame(GameStyle.Extended, GameMode.OnePlayer);
        PlayWaveToItsEnd(gameSession);
        var playerSlot = gameSession.GetCurrent();

        playerSlot.RecordFamilyOnField(3, 3);
        playerSlot.RecordWaveCleared(false);

        Assert.Equal(1, playerSlot.Statistics.WholeFamilyRescuesInARow);
    }

    [Theory]
    [InlineData(GameStyle.Extended, new[] { "BONUS", "WAVE" })]
    [InlineData(GameStyle.Classic, new string[0])]
    public void TheRobotSaysBonusWave_AsABonusRoomStarts(GameStyle gameStyle, string[] expectedWords)
    {
        var voice = new FakeSpeechVoice { TicksPerLine = 1 };
        Speech.Initialise(voice);
        Speech.AttractMuted = false;
        try
        {
            var playingState = new PlayingState(TestGameStateParams.Create(), CreateGame(gameStyle, GameMode.OnePlayer));
            var gameStateManager = new GameStateManager(playingState);
            for (var tick = 0; tick < 10; tick++)
            {
                playingState.Update(new GameTime(), gameStateManager);
                Speech.Tick();
                voice.Tick();
            }

            Assert.Equal(expectedWords, voice.SpokenLineNames);
        }
        finally
        {
            Speech.ResetForTesting();
        }
    }

    [Fact]
    public void InAClassicGame_TheSameWaveIsTheArcades()
    {
        var gameSession = CreateGame(GameStyle.Classic, GameMode.OnePlayer);

        var playField = new PlayingState(TestGameStateParams.Create(), gameSession).GetPlayField();

        Assert.Null(playField.TimeLimit);
        Assert.Equal(35, playField.PlayfieldEntities.Grunts.Count);
        Assert.Empty(playField.PlayfieldEntities.IndestructibleElectrodes);
    }

    private GameSession CreateGame(GameStyle gameStyle, GameMode gameMode)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return GameSession.CreateNewGame(gameMode, _skipWaveInputSource, _skipWaveInputSource, gameSettings: gameSettings, startingWave: BonusRoomWave);
    }

    /// <summary>Starts the current wave and ends it with the skip-wave key, which takes the same way out as the time running out.</summary>
    /// <param name="gameSession">The game.</param>
    /// <returns>The playfield as it was at the end.</returns>
    private PlayField PlayWaveToItsEnd(GameSession gameSession)
    {
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);

        // The skip-wave key must be seen up before it goes down.
        _skipWaveInputSource.IsSkipWaveHeld = false;
        playingState.Update(new GameTime(), gameStateManager);
        _skipWaveInputSource.IsSkipWaveHeld = true;
        playingState.Update(new GameTime(), gameStateManager);

        Assert.IsType<WaveClearState>(gameStateManager.CurrentGameState);
        return playingState.GetPlayField();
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
