using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Persistence;
using Robotron2084.Playfield;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Gameplay;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     How a bonus wave, with one grunt and a big family, is played (port only). No game gives a player one, so each test puts
///     the player in it.
/// </summary>
public sealed class PlayingStateBonusWaveTests
{
    private const int WaveAfterTheBonusWave = 4;

    private readonly SkipWaveInputSource _skipWaveInputSource = new();

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void ABonusWave_ComesBetweenTwoWaves(GameMode gameMode)
    {
        var gameSession = CreateGameInBonusWave(gameMode);

        PlayWave(gameSession, playField =>
        {
            Assert.True(playField.WaveParams.IsEarnedBonusWave);
            Assert.Equal(1, playField.PlayfieldEntities.Grunts.CountAlive());
            Assert.Equal(1, playField.PlayfieldEntities.CountAliveEnemiesWhoMustDie());
            Assert.Empty(playField.PlayfieldEntities.Hulks);
            Assert.Empty(playField.PlayfieldEntities.Electrodes);
            Assert.Equal(30, playField.PlayfieldEntities.FamilyList.CountAlive());
            RescueEveryone(playField);
            foreach (var grunt in playField.PlayfieldEntities.Grunts)
                grunt.Kill();

            Assert.True(playField.IsWaveCleared());
        });

        Assert.Equal(WaveAfterTheBonusWave, gameSession.GetCurrent().Wave);
        Assert.Equal(0, gameSession.GetCurrent().Statistics.WholeFamilyRescuesInARow);
        PlayWave(gameSession, playField =>
        {
            Assert.False(playField.WaveParams.IsEarnedBonusWave);
            Assert.Equal(34, playField.PlayfieldEntities.Grunts.CountAlive());
        });
    }

    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous)]
    public void RescuingEveryoneInEveryWave_BringsNoBonusWave(GameStyle gameStyle, GameMode gameMode)
    {
        var gameSession = CreateGame(gameStyle, gameMode);

        for (var wave = 1; wave <= 7; wave++)
        {
            PlayWave(gameSession, playField =>
            {
                Assert.False(playField.WaveParams.IsEarnedBonusWave);
                RescueEveryone(playField);
            });
            Assert.Equal(wave + 1, gameSession.GetCurrent().Wave);
        }
    }

    [Fact]
    public void ADeathInTheBonusWave_ComesBackToWhatWasLeftOfIt()
    {
        var gameSession = CreateGameInBonusWave(GameMode.OnePlayer);
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);
        playingState.Update(new GameTime(), gameStateManager);
        var firstPlayField = playingState.GetPlayField();
        Rescue(firstPlayField, 10);
        firstPlayField.Players.SetInvincibleForTesting(false);
        firstPlayField.Player.Kill();
        for (var tick = 0; tick < 1000 && ReferenceEquals(firstPlayField, playingState.GetPlayField()); tick++)
            playingState.Update(new GameTime(), gameStateManager);

        var playField = playingState.GetPlayField();
        Assert.NotSame(firstPlayField, playField);
        Assert.True(playField.WaveParams.IsEarnedBonusWave);
        Assert.Equal(1, playField.PlayfieldEntities.Grunts.CountAlive());
        Assert.Equal(20, playField.PlayfieldEntities.FamilyList.CountAlive());
    }

    /// <summary>Starts an EXTENDED game in which every player is about to play a bonus wave.</summary>
    /// <param name="gameMode">The game mode.</param>
    private GameSession CreateGameInBonusWave(GameMode gameMode)
    {
        var gameSession = CreateGame(GameStyle.Extended, gameMode);
        foreach (var playerSlot in gameSession.PlayerSlots)
        {
            playerSlot.Wave = WaveAfterTheBonusWave;
            playerSlot.SavedWaveParams = BonusWaveTable.GetWaveParams(WaveAfterTheBonusWave, GameSettings.RecommendedDifficulty);
        }

        return gameSession;
    }

    private GameSession CreateGame(GameStyle gameStyle, GameMode gameMode)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return GameSession.CreateNewGame(gameMode, _skipWaveInputSource, _skipWaveInputSource, gameSettings: gameSettings);
    }

    /// <summary>Starts the player's next wave, lets something happen on its field, and ends it with the skip-wave key.</summary>
    /// <param name="gameSession">The game.</param>
    /// <param name="play">What happens on the field.</param>
    private void PlayWave(GameSession gameSession, Action<PlayField> play)
    {
        var playingState = new PlayingState(TestGameStateParams.Create(), gameSession);
        var gameStateManager = new GameStateManager(playingState);

        // The skip-wave key must be seen up before it goes down.
        _skipWaveInputSource.IsSkipWaveHeld = false;
        playingState.Update(new GameTime(), gameStateManager);
        play(playingState.GetPlayField());
        _skipWaveInputSource.IsSkipWaveHeld = true;
        playingState.Update(new GameTime(), gameStateManager);
    }

    private static void RescueEveryone(PlayField playField)
    {
        Rescue(playField, int.MaxValue);
    }

    private static void Rescue(PlayField playField, int count)
    {
        foreach (var familyMember in playField.PlayfieldEntities.FamilyList.Where(familyMember => familyMember.IsAlive()).Take(count).ToList())
        {
            familyMember.Rescue();
            playField.PlayfieldPlayers.GetState(playField.Player).CountRescuedFamilyMembers();
        }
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
