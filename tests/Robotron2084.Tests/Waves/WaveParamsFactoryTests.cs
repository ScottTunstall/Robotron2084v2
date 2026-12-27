using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>The wave a player is given depends on how they are doing, as well as on the game's settings.</summary>
public sealed class WaveParamsFactoryTests
{
    private readonly PlayerSlot _playerSlot = new(1, new FakeInputSource(), new LivesCounter(3), 4, new ScoreBoard(0));

    [Fact]
    public void WhatWasLeftAfterADeath_ComesBeforeAFreshWave()
    {
        var saved = new WaveParams(20, GruntCount: 3);
        _playerSlot.SavedWaveParams = saved;

        Assert.Equal(saved, GetWaveParams(GameStyle.Extended, GameMode.OnePlayer));
    }

    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous)]
    public void WaveOneHasChristmasTrees_InDecemberOnly_InEveryGame(GameStyle gameStyle, GameMode gameMode)
    {
        _playerSlot.Wave = 1;

        for (var month = 1; month <= 12; month++)
            Assert.Equal(month == 12, GetWaveParams(gameStyle, gameMode, month).EnableXmasTreeElectrodes);
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    public void NoOtherClassicWaveHasChristmasTrees_AndNoneHasPresents_EvenInDecember(GameMode gameMode)
    {
        for (var wave = 1; wave <= 60; wave++)
        {
            _playerSlot.Wave = wave;
            var waveParams = GetWaveParams(GameStyle.Classic, gameMode, 12);
            Assert.True(waveParams.EnableXmasTreeElectrodes == (wave == 1), $"wave {wave}");
            Assert.False(waveParams.EnableXmasPresentElectrodes, $"wave {wave}");
        }
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void ExtendedWavesOneToSeven_HaveTreesAndPresents_InDecemberOnly(GameMode gameMode)
    {
        for (var wave = 1; wave <= 60; wave++)
        {
            _playerSlot.Wave = wave;
            var december = GetWaveParams(GameStyle.Extended, gameMode, 12);
            var november = GetWaveParams(GameStyle.Extended, gameMode, 11);
            Assert.True(december.EnableXmasTreeElectrodes == wave <= 7, $"wave {wave}");
            Assert.True(december.EnableXmasPresentElectrodes == wave <= 7, $"wave {wave}");
            Assert.Equal(november, december with { EnableXmasTreeElectrodes = false, EnableXmasPresentElectrodes = false });
            Assert.False(november.EnableXmasTreeElectrodes || november.EnableXmasPresentElectrodes, $"wave {wave}");
        }
    }

    [Fact]
    public void TheChristmasTrees_ChangeNothingElseAboutTheWave()
    {
        _playerSlot.Wave = 1;

        var december = GetWaveParams(GameStyle.Classic, GameMode.OnePlayer, 12);

        Assert.Equal(GetWaveParams(GameStyle.Classic, GameMode.OnePlayer, 11), december with { EnableXmasTreeElectrodes = false });
    }

    private WaveParams GetWaveParams(GameStyle gameStyle, GameMode gameMode, int month = 6)
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        gameSettings.GameStyle = gameStyle;
        return new WaveParamsFactory(gameSettings, gameMode, FakeTimeProvider.CreateForMonth(month)).Create(_playerSlot);
    }
}
