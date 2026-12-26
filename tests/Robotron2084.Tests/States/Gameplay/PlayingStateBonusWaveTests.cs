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
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>
///     An EXTENDED game plays a bonus wave, with one grunt and a big family, once the whole family has been rescued in three
///     waves in a row (port only).
/// </summary>
public sealed class PlayingStateBonusWaveTests
{
    private readonly SkipWaveInputSource _skipWaveInputSource = new();

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void RescuingEveryoneInThreeWaves_PlaysABonusWave_AndThenWave4(GameMode gameMode)
    {
        var gameSession = CreateGame(GameStyle.Extended, gameMode);
        for (var wave = 1; wave <= 3; wave++)
        {
            PlayWave(gameSession, playField =>
            {
                Assert.False(playField.WaveParams.IsBonusWave);
                RescueEveryone(playField);
            });
        }

        PlayWave(gameSession, playField =>
        {
            Assert.True(playField.WaveParams.IsBonusWave);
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

        Assert.Equal(4, gameSession.GetCurrent().Wave);
        Assert.Equal(0, gameSession.GetCurrent().Statistics.WholeFamilyRescuesInARow);
        PlayWave(gameSession, playField => Assert.Equal(34, playField.PlayfieldEntities.Grunts.CountAlive()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(21)]
    [InlineData(39)]
    public void AnyThreeWavesInARow_EarnABonusWave_AndThenItTakesThreeMore(int firstWave)
    {
        var gameSession = CreateGame(GameStyle.Extended, GameMode.OnePlayer);
        gameSession.GetCurrent().Wave = firstWave;
        List<bool> areBonusWaves = [];

        while (areBonusWaves.Count < 8)
            PlayWave(gameSession, playField =>
            {
                // A bonus room does not count as one of the waves in a row.
                if (!playField.WaveParams.IsSpecialWave)
                    areBonusWaves.Add(playField.WaveParams.IsBonusWave);

                RescueEveryone(playField);
            });

        Assert.Equal([false, false, false, true, false, false, false, true], areBonusWaves);
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void AClassicGame_NeverPlaysABonusWave(GameMode gameMode)
    {
        var gameSession = CreateGame(GameStyle.Classic, gameMode);

        for (var wave = 1; wave <= 7; wave++)
        {
            PlayWave(gameSession, playField =>
            {
                Assert.False(playField.WaveParams.IsBonusWave);
                RescueEveryone(playField);
            });
            Assert.Equal(wave + 1, gameSession.GetCurrent().Wave);
        }
    }

    [Fact]
    public void AFamilyMemberKilledInTheThirdWave_MeansNoBonusWave()
    {
        var gameSession = CreateGame(GameStyle.Extended, GameMode.OnePlayer);
        PlayWave(gameSession, RescueEveryone);
        PlayWave(gameSession, RescueEveryone);

        PlayWave(gameSession, playField =>
        {
            playField.PlayfieldEntities.FamilyList[0].Kill();
            RescueEveryone(playField);
        });

        Assert.Equal(4, gameSession.GetCurrent().Wave);
        PlayWave(gameSession, playField => Assert.False(playField.WaveParams.IsBonusWave));
    }

    [Fact]
    public void ADeathInTheBonusWave_ComesBackToWhatWasLeftOfIt()
    {
        var gameSession = CreateGame(GameStyle.Extended, GameMode.OnePlayer);
        for (var wave = 1; wave <= 3; wave++)
            PlayWave(gameSession, RescueEveryone);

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
        Assert.True(playField.WaveParams.IsBonusWave);
        Assert.Equal(1, playField.PlayfieldEntities.Grunts.CountAlive());
        Assert.Equal(20, playField.PlayfieldEntities.FamilyList.CountAlive());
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
