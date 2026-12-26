using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.Menus;
using Robotron2084.States.Menus.Models;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>The settings pages' logic (notes §131): Up/Down to select, Enter to edit, Left/Right to step a value.</summary>
public sealed class SettingsMenuTests
{
    [Fact]
    public void EnterDoesNothingOnAnActionRowThatStillReadsNo()
    {
        var settingsMenu = new SettingsMenu();
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, SettingsRow.RestoreFactory);

        Assert.Equal(SettingsAction.None, settingsMenu.Edit(gameSettings));
    }

    [Theory]
    [InlineData(25, 30)]
    [InlineData(50, 0)]
    public void EnterMovesANumberOnAndGoesRoundAfterTheLast(int before, int after)
    {
        var settingsMenu = new SettingsMenu(SettingsPage.GameSettings);
        var gameSettings = new GameSettings { ExtraLifeEvery = before };

        Assert.Equal(SettingsAction.SettingChanged, settingsMenu.Edit(gameSettings));
        Assert.Equal(after, gameSettings.ExtraLifeEvery);
    }

    [Theory]
    [InlineData(SettingsRow.GameSettingsPage, SettingsAction.OpenGameSettings)]
    [InlineData(SettingsRow.SoundSettingsPage, SettingsAction.OpenSoundSettings)]
    public void EnterOnALinkOpensTheSubPage(SettingsRow row, SettingsAction action)
    {
        var settingsMenu = new SettingsMenu();
        GoTo(settingsMenu, row);

        Assert.Equal(action, settingsMenu.Edit(new GameSettings()));
    }

    [Theory]
    [InlineData(SettingsRow.MasterVolume)]
    [InlineData(SettingsRow.EffectsVolume)]
    [InlineData(SettingsRow.BerzerkSpeechVolume)]
    [InlineData(SettingsRow.GorfSpeechVolume)]
    [InlineData(SettingsRow.GeneralSpeechVolume)]
    public void LeftAndRightReduceAndIncreaseAVolumeWithinItsRange(SettingsRow row)
    {
        var settingsMenu = new SettingsMenu(SettingsPage.SoundSettings);
        var gameSettings = new GameSettings
        {
            MasterVolume = 5, EffectsVolume = 5, BerzerkSpeechVolume = 5, GorfSpeechVolume = 5, GeneralSpeechVolume = 5
        };
        GoTo(settingsMenu, row);

        settingsMenu.Change(gameSettings, -1);
        Assert.Equal("4", settingsMenu.GetValue(gameSettings, row));

        for (var press = 0; press < 20; press++)
            settingsMenu.Change(gameSettings, -1);
        Assert.Equal("0", settingsMenu.GetValue(gameSettings, row));

        for (var press = 0; press < 20; press++)
            settingsMenu.Change(gameSettings, 1);
        Assert.Equal("10", settingsMenu.GetValue(gameSettings, row));

        settingsMenu.Edit(gameSettings);
        Assert.Equal("10", settingsMenu.GetValue(gameSettings, row));
    }

    [Theory]
    [InlineData(SettingsRow.MasterVolume)]
    [InlineData(SettingsRow.EffectsVolume)]
    [InlineData(SettingsRow.BerzerkSpeechVolume)]
    [InlineData(SettingsRow.GorfSpeechVolume)]
    [InlineData(SettingsRow.GeneralSpeechVolume)]
    public void EnterOnAVolumeAsksForItToBeHeard(SettingsRow row)
    {
        var settingsMenu = new SettingsMenu(SettingsPage.SoundSettings);
        GoTo(settingsMenu, row);

        Assert.Equal(SettingsAction.PreviewVolume, settingsMenu.Edit(new GameSettings()));
    }

    [Fact]
    public void AnActionRowIsSetToYesByRightAndNoByLeft()
    {
        var settingsMenu = new SettingsMenu();
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, SettingsRow.RestoreFactory);

        Assert.False(settingsMenu.IsArmed(settingsMenu.GetRow(settingsMenu.Line)));

        settingsMenu.Change(gameSettings, 1);
        Assert.True(settingsMenu.IsArmed(settingsMenu.GetRow(settingsMenu.Line)));

        settingsMenu.Change(gameSettings, -1);
        Assert.False(settingsMenu.IsArmed(settingsMenu.GetRow(settingsMenu.Line)));
    }

    [Fact]
    public void HighScoreTableResetIsItsOwnAction()
    {
        var settingsMenu = new SettingsMenu();
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, SettingsRow.HighScoreReset);
        settingsMenu.Change(gameSettings, 1);

        Assert.Equal(SettingsAction.ResetHighScores, settingsMenu.Edit(gameSettings));
        Assert.False(settingsMenu.IsArmed(SettingsRow.HighScoreReset));
    }

    [Fact]
    public void LeftAndRightStepTheHighlightedValue()
    {
        var settingsMenu = new SettingsMenu(SettingsPage.GameSettings);
        var gameSettings = new GameSettings();

        settingsMenu.Change(gameSettings, 1);
        Assert.Equal(30, gameSettings.ExtraLifeEvery); // 25 -> 30

        settingsMenu.MoveDown();
        settingsMenu.Change(gameSettings, 1);
        Assert.Equal(4, gameSettings.TurnsPerPlayer);

        settingsMenu.MoveDown();
        settingsMenu.Change(gameSettings, -1);
        Assert.Equal(4, gameSettings.Difficulty);
    }

    [Fact]
    public void LeftAndRightTurnTheAttractSoundOffAndOn()
    {
        var settingsMenu = new SettingsMenu(SettingsPage.SoundSettings);
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, SettingsRow.AttractSound);

        Assert.Equal("OFF", settingsMenu.GetValue(gameSettings, SettingsRow.AttractSound));

        settingsMenu.Change(gameSettings, 1);
        Assert.True(gameSettings.AttractModeSoundEnabled);
        Assert.Equal("ON", settingsMenu.GetValue(gameSettings, SettingsRow.AttractSound));

        settingsMenu.Change(gameSettings, -1);
        Assert.False(gameSettings.AttractModeSoundEnabled);

        settingsMenu.Edit(gameSettings);
        Assert.True(gameSettings.AttractModeSoundEnabled);

        settingsMenu.Edit(gameSettings);
        Assert.False(gameSettings.AttractModeSoundEnabled);
    }

    [Fact]
    public void RestoreFactorySettingsPutsTheValuesBackAndDisarms()
    {
        var settingsMenu = new SettingsMenu();
        var gameSettings = new GameSettings
        { ExtraLifeEvery = 0, TurnsPerPlayer = 20, Difficulty = 10, AttractModeSoundEnabled = true };
        GoTo(settingsMenu, SettingsRow.RestoreFactory);
        settingsMenu.Change(gameSettings, 1);

        Assert.Equal(SettingsAction.RestoreFactorySettings, settingsMenu.Edit(gameSettings));
        Assert.Equal(25, gameSettings.ExtraLifeEvery);
        Assert.Equal(3, gameSettings.TurnsPerPlayer);
        Assert.Equal(5, gameSettings.Difficulty);
        Assert.False(gameSettings.AttractModeSoundEnabled);
        Assert.False(settingsMenu.IsArmed(SettingsRow.RestoreFactory));
    }

    [Fact]
    public void TheActionRowsReadNoUntilTheyAreSet()
    {
        var gameSettings = new GameSettings();
        var settingsMenu = new SettingsMenu();

        Assert.Equal("NO", settingsMenu.GetValue(gameSettings, SettingsRow.RestoreFactory));
        Assert.Equal(string.Empty, settingsMenu.GetActionHint(SettingsRow.RestoreFactory));

        GoTo(settingsMenu, SettingsRow.RestoreFactory);
        settingsMenu.Change(gameSettings, 1);

        Assert.Equal("YES", settingsMenu.GetValue(gameSettings, SettingsRow.RestoreFactory));
        Assert.Equal("PRESS ENTER", settingsMenu.GetActionHint(SettingsRow.RestoreFactory));
    }

    [Theory]
    [InlineData(SettingsRow.TankShellBug)]
    [InlineData(SettingsRow.BrainsChaseMikeyBug)]
    [InlineData(SettingsRow.BozoMode)]
    public void TheBugAndBozoRowsAreOnFromTheFactory_AndLeftTurnsThemOff(SettingsRow line)
    {
        var settingsMenu = new SettingsMenu(SettingsPage.GameSettings);
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, line);

        Assert.Equal("ON", settingsMenu.GetValue(gameSettings, line));
        Assert.Equal("RECOMMENDED", SettingsMenu.GetNote(gameSettings, line));

        settingsMenu.Change(gameSettings, -1);
        Assert.Equal("OFF", settingsMenu.GetValue(gameSettings, line));
        Assert.Equal(string.Empty, SettingsMenu.GetNote(gameSettings, line));

        // Only the highlighted row changed.
        var off = new[] { gameSettings.TankShellBugEnabled, gameSettings.BrainsChaseMikeyBugEnabled, gameSettings.BozoModeEnabled }
            .Count(on => !on);
        Assert.Equal(1, off);

        settingsMenu.Change(gameSettings, 1);
        Assert.Equal("ON", settingsMenu.GetValue(gameSettings, line));

        settingsMenu.Edit(gameSettings);
        Assert.Equal("OFF", settingsMenu.GetValue(gameSettings, line));
    }

    [Fact]
    public void ThePlayerProgChanceRow_IsNeverFromTheFactory_ShowsItsWords_AndEnterGoesRoundFromAlwaysToNever()
    {
        var settingsMenu = new SettingsMenu(SettingsPage.GameSettings);
        var gameSettings = new GameSettings();
        GoTo(settingsMenu, SettingsRow.PlayerProgChance);

        Assert.Equal("PLAYER PROG CHANCE", SettingsMenu.GetLabel(SettingsRow.PlayerProgChance));
        Assert.Equal("NEVER", settingsMenu.GetValue(gameSettings, SettingsRow.PlayerProgChance));
        Assert.Equal("SIMULTANEOUS ONLY", SettingsMenu.GetNote(gameSettings, SettingsRow.PlayerProgChance));

        string[] words = ["UNLIKELY", "FIFTY FIFTY", "LIKELY", "ALWAYS", "NEVER", "UNLIKELY"];
        foreach (var word in words)
        {
            settingsMenu.Edit(gameSettings);
            Assert.Equal(word, settingsMenu.GetValue(gameSettings, SettingsRow.PlayerProgChance));
        }

        settingsMenu.Change(gameSettings, -1);
        Assert.Equal(PlayerProgChance.Never, gameSettings.PlayerProgChance);
    }

    [Fact]
    public void TheCursorWrapsRoundThePage()
    {
        var settingsMenu = new SettingsMenu();

        settingsMenu.MoveUp();
        Assert.Equal(SettingsRow.HighScoreReset, settingsMenu.GetRow(settingsMenu.Line));

        settingsMenu.MoveDown();
        Assert.Equal(SettingsRow.GameSettingsPage, settingsMenu.GetRow(settingsMenu.Line));
    }

    [Theory]
    [InlineData(0, "EXTRA LIBERAL")]
    [InlineData(3, "LIBERAL")]
    [InlineData(5, "RECOMMENDED")]
    [InlineData(7, "CONSERVATIVE")]
    [InlineData(10, "EXTRA CONSERVATIVE")]
    public void TheDifficultyRowUsesTheRomsWordBands(int value, string note)
    {
        Assert.Equal(note,
            SettingsMenu.GetNote(new GameSettings { Difficulty = value }, SettingsRow.Difficulty));
    }

    [Theory]
    [InlineData(0, "0", "NO EXTRA MEN")]
    [InlineData(25, "25000", "RECOMMENDED")]
    [InlineData(50, "50000", "EXTRA CONSERVATIVE")]
    public void TheExtraLifeRowShowsTheArcadesValueAndWord(int value, string text, string note)
    {
        var gameSettings = new GameSettings { ExtraLifeEvery = value };
        var settingsMenu = new SettingsMenu();

        Assert.Equal(text, settingsMenu.GetValue(gameSettings, SettingsRow.ExtraLife));
        Assert.Equal(note, SettingsMenu.GetNote(gameSettings, SettingsRow.ExtraLife));
    }

    private static void GoTo(SettingsMenu settingsMenu, SettingsRow row)
    {
        settingsMenu.MoveTo(row);
    }
}
