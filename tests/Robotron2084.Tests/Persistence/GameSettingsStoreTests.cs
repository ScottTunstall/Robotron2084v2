using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Persistence;

/// <summary>
///     The settings INI file (notes §131). Like the controls file it must round-trip exactly, and a
///     missing file yields the factory values. Because it can be hand-edited, a value the cabinet
///     itself could not hold is ignored rather than putting the game into an unreachable state. A file
///     that EXISTS but cannot be opened throws a <see cref="PersistenceException" /> naming it (ERR-1):
///     silently falling back would let the next save overwrite the user's settings.
/// </summary>
public sealed class GameSettingsStoreTests
{
    [Fact]
    public void AFileThatCannotBeOpened_ThrowsNamingTheFile()
    {
        var path = TempFile();
        File.WriteAllText(path, "[game]\n");
        try
        {
            // Hold the file with no sharing so the store's read fails the way a locked file does;
            // the handle is released before the finally deletes the file.
            using var lockHandle = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);

            var exception = Assert.Throws<PersistenceException>(() => GameSettingsStore.Load(path));

            Assert.Contains(path, exception.Message); // the user must be told WHICH file failed
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AFileWithSettingsNoneOfWhichAreKnown_ThrowsNamingTheFile()
    {
        var path = TempFile();
        File.WriteAllText(path, "[setting]\ndifficulty=7\nturnsperplayer=5\n");
        try
        {
            var exception = Assert.Throws<PersistenceException>(() => GameSettingsStore.Load(path));

            Assert.Contains(path, exception.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AFileWithOnlyCommentsAndASection_YieldsTheFactorySettings()
    {
        var path = TempFile();
        File.WriteAllText(path, "; nothing set yet\n[game]\n");
        try
        {
            var loaded = GameSettingsStore.Load(path);

            Assert.Equal(3, loaded.Difficulty);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AFileWithOneKnownSettingAmongUnknownOnes_Loads()
    {
        var path = TempFile();
        File.WriteAllText(path, "[game]\nnotasetting=3\ndifficulty=7\n");
        try
        {
            var loaded = GameSettingsStore.Load(path);

            Assert.Equal(7, loaded.Difficulty);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AFileWithOnlyTheGeneralSpeechVolume_Loads()
    {
        var path = TempFile();
        File.WriteAllText(path, "[game]\ngeneralvolume=4\n");
        try
        {
            var loaded = GameSettingsStore.Load(path);

            Assert.Equal(4, loaded.GeneralSpeechVolume);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void EverySettingWrittenIsOneThatLoadsOnItsOwn()
    {
        var lines = GameSettingsStore.Write(GameSettings.CreateFactoryDefaults()).ReplaceLineEndings("\n").Split('\n');
        var path = TempFile();
        try
        {
            foreach (var line in lines.Where(line => line.Contains('=') && !line.StartsWith(';')))
            {
                File.WriteAllText(path, $"[game]\n{line}\n");

                Assert.Null(Record.Exception(() => GameSettingsStore.Load(path)));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void EverythingSurvivesARoundTrip()
    {
        var path = TempFile();
        try
        {
            var gameSettings = new GameSettings
            { ExtraLifeEvery = 50, TurnsPerPlayer = 5, Difficulty = 10, AttractModeSoundEnabled = false };

            GameSettingsStore.Save(path, gameSettings);
            var loaded = GameSettingsStore.Load(path);

            Assert.Equal(50, loaded.ExtraLifeEvery);
            Assert.Equal(5, loaded.TurnsPerPlayer);
            Assert.Equal(10, loaded.Difficulty);
            Assert.False(loaded.AttractModeSoundEnabled);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void MissingFile_YieldsTheFactorySettings()
    {
        var loaded = GameSettingsStore.Load(TempFile());

        Assert.Equivalent(GameSettings.CreateFactoryDefaults(), loaded, strict: true);
    }

    [Theory]
    [InlineData("extramanevery=17")] // off the ROM's five-stop list
    [InlineData("extramanevery=1000")]
    public void OutOfRangeValuesAreIgnored(string line)
    {
        var loaded = GameSettingsStore.Parse(["[game]", line]);

        Assert.Equal(25, loaded.ExtraLifeEvery);
    }

    [Fact]
    public void TheAttractSoundFlagIsSavedAndAnythingButZeroOrOneIsIgnored()
    {
        Assert.False(GameSettingsStore.Parse(["[game]", "attractsound=0"]).AttractModeSoundEnabled);
        Assert.True(GameSettingsStore.Parse(["[game]", "attractsound=1"]).AttractModeSoundEnabled);
        Assert.True(GameSettingsStore.Parse(["[game]", "attractsound=7"])
            .AttractModeSoundEnabled); // ignored: the factory value (on) stays
    }

    [Fact]
    public void TheBugAndBozoSwitchesAreOnUnlessTheFileSaysOff_AndSurviveARoundTrip()
    {
        var factory = GameSettingsStore.Parse(["[game]"]);
        Assert.True(factory.TankShellBugEnabled);
        Assert.True(factory.BrainsChaseMikeyBugEnabled);
        Assert.True(factory.BozoModeEnabled);

        var off = new GameSettings
        { TankShellBugEnabled = false, BrainsChaseMikeyBugEnabled = false, BozoModeEnabled = false };
        var loaded = GameSettingsStore.Parse(GameSettingsStore.Write(off).Split(Environment.NewLine));
        Assert.False(loaded.TankShellBugEnabled);
        Assert.False(loaded.BrainsChaseMikeyBugEnabled);
        Assert.False(loaded.BozoModeEnabled);

        // Anything but 0 or 1 is ignored, so the factory value (on) stays.
        Assert.True(GameSettingsStore.Parse(["[game]", "tankshellbug=7"]).TankShellBugEnabled);
    }

    [Theory]
    [InlineData("brainschasemikeybug=-1")]
    [InlineData("brainschasemikeybug=2")]
    [InlineData("bozomode=-1")]
    [InlineData("bozomode=2")]
    public void ABugOrBozoSwitchThatIsNotOnOrOffIsIgnored(string line)
    {
        var loaded = GameSettingsStore.Parse(["[game]", line]);

        Assert.True(loaded.BrainsChaseMikeyBugEnabled);
        Assert.True(loaded.BozoModeEnabled);
    }

    [Fact]
    public void TheGameStyleIsClassicUnlessTheFileSaysExtended_AndAnythingElseIsIgnored()
    {
        Assert.Equal(GameStyle.Classic, GameSettingsStore.Parse(["[game]"]).GameStyle);
        Assert.Equal(GameStyle.Extended, GameSettingsStore.Parse(["[game]", "gamestyle=1"]).GameStyle);
        Assert.Equal(GameStyle.Classic, GameSettingsStore.Parse(["[game]", "gamestyle=0"]).GameStyle);
        Assert.Equal(GameStyle.Classic, GameSettingsStore.Parse(["[game]", "gamestyle=7"]).GameStyle);
    }

    [Fact]
    public void TheGameStyleSurvivesARoundTrip()
    {
        var gameSettings = new GameSettings { GameStyle = GameStyle.Extended };

        var loaded = GameSettingsStore.Parse(GameSettingsStore.Write(gameSettings).Split('\n'));

        Assert.Equal(GameStyle.Extended, loaded.GameStyle);
    }

    [Fact]
    public void TheNotAiSlopPageIsShownUnlessTheFileSaysNeverAgain_AndAnythingElseIsIgnored()
    {
        Assert.False(GameSettingsStore.Parse(["[game]"]).NeverShowNotAiSlopPageAgain);
        Assert.True(GameSettingsStore.Parse(["[game]", "nevershownotaisloppageagain=1"]).NeverShowNotAiSlopPageAgain);
        Assert.False(GameSettingsStore.Parse(["[game]", "nevershownotaisloppageagain=0"]).NeverShowNotAiSlopPageAgain);
        Assert.False(GameSettingsStore.Parse(["[game]", "nevershownotaisloppageagain=7"]).NeverShowNotAiSlopPageAgain);
    }

    [Fact]
    public void NeverShowingTheNotAiSlopPageAgainSurvivesARoundTrip()
    {
        var gameSettings = new GameSettings { NeverShowNotAiSlopPageAgain = true };

        var loaded = GameSettingsStore.Parse(GameSettingsStore.Write(gameSettings).Split('\n'));

        Assert.True(loaded.NeverShowNotAiSlopPageAgain);
    }

    [Fact]
    public void TheSpeechIsLouderThanTheEffectsFromTheFactory_AndBothSpeakersMatch()
    {
        var factory = GameSettingsStore.Parse(["[game]"]);

        Assert.True(factory.BerzerkSpeechVolume > factory.EffectsVolume);
        Assert.Equal(factory.BerzerkSpeechVolume, factory.GorfSpeechVolume);
    }

    [Fact]
    public void TheVolumesSurviveARoundTrip()
    {
        var gameSettings = new GameSettings
        {
            MasterVolume = 4, EffectsVolume = 0, BerzerkSpeechVolume = 7, GorfSpeechVolume = 2, GeneralSpeechVolume = 9
        };

        var loaded = GameSettingsStore.Parse(GameSettingsStore.Write(gameSettings).Split('\n'));

        Assert.Equal(4, loaded.MasterVolume);
        Assert.Equal(0, loaded.EffectsVolume);
        Assert.Equal(7, loaded.BerzerkSpeechVolume);
        Assert.Equal(2, loaded.GorfSpeechVolume);
        Assert.Equal(9, loaded.GeneralSpeechVolume);
    }

    [Fact]
    public void AFileFromBeforeTheMasterVolume_IsAsLoudAsItWas()
    {
        var loaded = GameSettingsStore.Parse(["[game]", "effectsvolume=6", "berzerkvolume=8"]);

        Assert.Equal(GameSettings.MaxVolume, loaded.MasterVolume);
        Assert.Equal(6, loaded.EffectsVolume);
        Assert.Equal(8, loaded.BerzerkSpeechVolume);
    }

    [Fact]
    public void ThePlayerProgChanceSurvivesARoundTrip()
    {
        var gameSettings = new GameSettings { PlayerProgChance = PlayerProgChance.Likely };

        var loaded = GameSettingsStore.Parse(GameSettingsStore.Write(gameSettings).Split('\n'));

        Assert.Equal(PlayerProgChance.Likely, loaded.PlayerProgChance);
    }

    [Theory]
    [InlineData("playerprogchance=-1")]
    [InlineData("playerprogchance=5")]
    public void APlayerProgChanceOffItsStopsIsIgnored(string line)
    {
        var loaded = GameSettingsStore.Parse(["[game]", line]);

        Assert.Equal(GameSettings.FactoryPlayerProgChance, loaded.PlayerProgChance);
    }

    [Theory]
    [InlineData("mastervolume=-1")]
    [InlineData("mastervolume=11")]
    [InlineData("effectsvolume=-1")]
    [InlineData("effectsvolume=11")]
    [InlineData("berzerkvolume=11")]
    [InlineData("gorfvolume=-1")]
    [InlineData("generalvolume=11")]
    public void AVolumeOutsideItsRangeIsIgnored(string line)
    {
        var loaded = GameSettingsStore.Parse(["[game]", line]);

        Assert.Equal(GameSettings.FactoryMasterVolume, loaded.MasterVolume);
        Assert.Equal(GameSettings.FactoryEffectsVolume, loaded.EffectsVolume);
        Assert.Equal(GameSettings.FactoryBerzerkSpeechVolume, loaded.BerzerkSpeechVolume);
        Assert.Equal(GameSettings.FactoryGorfSpeechVolume, loaded.GorfSpeechVolume);
        Assert.Equal(GameSettings.FactoryGeneralSpeechVolume, loaded.GeneralSpeechVolume);
    }

    [Fact]
    public void UnknownKeysAndSectionsAreIgnored()
    {
        var loaded = GameSettingsStore.Parse(
        [
            "; a comment",
            "[somethingelse]",
            "difficulty=1",
            "[game]",
            "# another comment",
            "notasetting=99",
            "difficulty=1"
        ]);

        Assert.Equal(1, loaded.Difficulty);
        Assert.Equal(25, loaded.ExtraLifeEvery); // untouched
    }

    [Theory]
    [InlineData("turnsperplayer=0")]
    [InlineData("turnsperplayer=21")]
    [InlineData("difficulty=11")]
    public void ValuesOutsideTheRomsRangeAreIgnored(string line)
    {
        var loaded = GameSettingsStore.Parse(["[game]", line]);

        Assert.Equal(3, loaded.TurnsPerPlayer);
        Assert.Equal(3, loaded.Difficulty);
    }

    private static string TempFile()
    {
        return Path.Combine(Path.GetTempPath(), $"robotron-settings-{Guid.NewGuid():N}.ini");
    }
}
