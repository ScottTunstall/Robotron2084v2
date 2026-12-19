using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>The wave a player is given depends on how they are doing, as well as on the game's settings.</summary>
public sealed class WaveParamsSelectorTests
{
    private readonly PlayerSlot _playerSlot = new(1, new FakeInputSource(), new LivesCounter(3), 4, new ScoreBoard(0));

    [Theory]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer, 2, false)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer, 3, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate, 3, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous, 3, true)]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer, 3, false)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerAlternate, 3, false)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerSimultaneous, 3, false)]
    public void ABonusWave_IsGivenToAnExtendedPlayer_AfterThreeWholeFamilyRescuesInARow(GameStyle gameStyle, GameMode gameMode,
        int rescuesInARow, bool isExpected)
    {
        _playerSlot.Statistics.WholeFamilyRescuesInARow = rescuesInARow;

        Assert.Equal(isExpected, GetWaveParams(gameStyle, gameMode).IsBonusWave);
    }

    [Fact]
    public void RescuesThatWereNotInARow_DoNotEarnABonusWave()
    {
        _playerSlot.Statistics.WholeFamilyRescues = 20;
        _playerSlot.Statistics.WholeFamilyRescuesInARow = 1;

        Assert.False(GetWaveParams(GameStyle.Extended, GameMode.OnePlayer).IsBonusWave);
    }

    [Fact]
    public void WhatWasLeftAfterADeath_ComesBeforeABonusWave()
    {
        var saved = new WaveParams(20, GruntCount: 3);
        _playerSlot.SavedWaveParams = saved;
        _playerSlot.Statistics.WholeFamilyRescuesInARow = 3;

        Assert.Equal(saved, GetWaveParams(GameStyle.Extended, GameMode.OnePlayer));
    }

    private WaveParams GetWaveParams(GameStyle gameStyle, GameMode gameMode)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return new WaveParamsSelector(gameSettings, gameMode).GetWaveParams(_playerSlot);
    }
}
