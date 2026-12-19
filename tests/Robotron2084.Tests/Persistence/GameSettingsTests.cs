using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Persistence;

/// <summary>The GAME ADJUSTMENT settings' values and ranges (notes §131), which are the ROM's own.</summary>
public sealed class GameSettingsTests
{
    [Fact]
    public void AttractModeSoundIsTurnedOffByLeftAndOnByRight()
    {
        var gameSettings = new GameSettings();

        gameSettings.BumpAttractModeSound(-1);
        Assert.False(gameSettings.AttractModeSoundEnabled);

        gameSettings.BumpAttractModeSound(1);
        Assert.True(gameSettings.AttractModeSoundEnabled);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void DifficultyClampsToTheRomsRange(int difficulty)
    {
        var gameSettings = new GameSettings { Difficulty = difficulty };

        gameSettings.BumpDifficulty(difficulty == 0 ? -1 : 1);
        Assert.Equal(difficulty, gameSettings.Difficulty);
    }

    [Fact]
    public void ExtraLifeEveryStepsThroughTheRomsFiveStopsAndStopsAtTheEnds()
    {
        var gameSettings = GameSettings.CreateFactoryDefaults(); // 25

        gameSettings.BumpExtraLifeEvery(1);
        Assert.Equal(30, gameSettings.ExtraLifeEvery);

        gameSettings.BumpExtraLifeEvery(1);
        Assert.Equal(50, gameSettings.ExtraLifeEvery);

        gameSettings.BumpExtraLifeEvery(1); // already at the top
        Assert.Equal(50, gameSettings.ExtraLifeEvery);

        for (var i = 0; i < 5; i++)
            gameSettings.BumpExtraLifeEvery(-1);

        Assert.Equal(0, gameSettings.ExtraLifeEvery);
        Assert.Equal(0, gameSettings.GetExtraLifeEveryPoints());
    }

    [Fact]
    public void ExtraLifeEveryUsesTheItemsOwnValuesWhenTheSettingIsOffTheList()
    {
        var gameSettings = new GameSettings { ExtraLifeEvery = 17 };

        gameSettings.BumpExtraLifeEvery(1);

        Assert.Equal(30, gameSettings.ExtraLifeEvery); // steps on from the factory stop, 25
    }

    [Fact]
    public void FactorySettingsAreTheArcardsRecommendedStops()
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();

        Assert.Equal(25, gameSettings.ExtraLifeEvery);
        Assert.Equal(25_000, gameSettings.GetExtraLifeEveryPoints());
        Assert.Equal(3, gameSettings.TurnsPerPlayer);
        Assert.Equal(GameSettings.RecommendedDifficulty, gameSettings.Difficulty);
        Assert.False(gameSettings.AttractModeSoundEnabled); // the port's demo is silent until the operator turns it on
    }

    [Theory]
    [InlineData(true, false, false)] // attract sound on: the attract keeps its sound
    [InlineData(false, false, false)] // ...and a real game is never silenced
    [InlineData(true, true, true)] // attract sound off + an attract screen: silence
    [InlineData(false, true, false)] // ...but a real game still has sound
    public void OnlyAnAttractScreenWithTheSoundSettingOffIsSilent(bool isAttractVisible, bool soundOff, bool expected)
    {
        var gameSettings = new GameSettings { AttractModeSoundEnabled = !soundOff };

        Assert.Equal(expected, gameSettings.IsAttractSilent(isAttractVisible));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(20, true)]
    [InlineData(25, true)]
    [InlineData(30, true)]
    [InlineData(50, true)]
    [InlineData(10, false)]
    [InlineData(17, false)]
    [InlineData(100, false)]
    public void OnlyTheRomsFiveStopsAreValidExtraLifeValues(int value, bool expected)
    {
        Assert.Equal(expected, GameSettings.IsExtraLifeEveryValue(value));
    }

    [Fact]
    public void ResetToFactoryRestoresEverySetting()
    {
        var gameSettings = new GameSettings
        {
            ExtraLifeEvery = 0,
            TurnsPerPlayer = 20,
            Difficulty = 10,
            AttractModeSoundEnabled = true,
            TankShellBugEnabled = false,
            BrainsChaseMikeyBugEnabled = false,
            BozoModeEnabled = false,
            EffectsVolume = 10,
            BerzerkSpeechVolume = 0,
            GorfSpeechVolume = 0,
            PlayerProgChance = PlayerProgChance.Always
        };

        gameSettings.ResetToFactory();

        Assert.Equal(25, gameSettings.ExtraLifeEvery);
        Assert.Equal(3, gameSettings.TurnsPerPlayer);
        Assert.Equal(5, gameSettings.Difficulty);
        Assert.False(gameSettings.AttractModeSoundEnabled);
        Assert.True(gameSettings.TankShellBugEnabled);
        Assert.True(gameSettings.BrainsChaseMikeyBugEnabled);
        Assert.True(gameSettings.BozoModeEnabled);
        Assert.Equal(3, gameSettings.EffectsVolume);
        Assert.Equal(10, gameSettings.BerzerkSpeechVolume);
        Assert.Equal(10, gameSettings.GorfSpeechVolume);
        Assert.Equal(PlayerProgChance.Never, gameSettings.PlayerProgChance);
    }

    [Fact]
    public void ThePlayerProgChanceIsNeverFromTheFactory()
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();

        Assert.Equal(PlayerProgChance.Never, gameSettings.PlayerProgChance);
    }

    [Theory]
    [InlineData(PlayerProgChance.Unlikely, 1, PlayerProgChance.FiftyFifty)]
    [InlineData(PlayerProgChance.FiftyFifty, 1, PlayerProgChance.Likely)]
    [InlineData(PlayerProgChance.Likely, 1, PlayerProgChance.Always)]
    [InlineData(PlayerProgChance.Unlikely, -1, PlayerProgChance.Never)]
    [InlineData(PlayerProgChance.Never, -1, PlayerProgChance.Never)]
    [InlineData(PlayerProgChance.Always, 1, PlayerProgChance.Always)]
    public void ThePlayerProgChanceStepsOneStop_FromNeverToAlways(PlayerProgChance before, int direction, PlayerProgChance after)
    {
        var gameSettings = new GameSettings { PlayerProgChance = before };

        gameSettings.BumpPlayerProgChance(direction);

        Assert.Equal(after, gameSettings.PlayerProgChance);
    }

    [Fact]
    public void TheGameStyleStartsClassic_AndTogglesToExtendedAndBack_AndRestoringTheFactorySettingsLeavesIt()
    {
        var gameSettings = GameSettings.CreateFactoryDefaults();
        Assert.Equal(GameStyle.Classic, gameSettings.GameStyle);

        gameSettings.ToggleGameStyle();
        Assert.Equal(GameStyle.Extended, gameSettings.GameStyle);

        gameSettings.ResetToFactory();
        Assert.Equal(GameStyle.Extended, gameSettings.GameStyle);

        gameSettings.ToggleGameStyle();
        Assert.Equal(GameStyle.Classic, gameSettings.GameStyle);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void TurnsPerPlayerClampsToTheRomsRange(int turns)
    {
        var gameSettings = new GameSettings { TurnsPerPlayer = turns };

        gameSettings.BumpTurnsPerPlayer(turns == 1 ? -1 : 1);
        Assert.Equal(turns, gameSettings.TurnsPerPlayer);
    }
}
