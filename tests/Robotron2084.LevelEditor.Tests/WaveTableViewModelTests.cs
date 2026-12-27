using System.Collections;
using System.IO;
using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>A wave table is changed and saved as the game reads it, and is never saved while something is wrong with it.</summary>
public sealed class WaveTableViewModelTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"robotron-editor-{Guid.NewGuid():N}.json");

    public WaveTableViewModelTests()
    {
        File.Copy(GetShippedPath("ExtendedWaveTable.json"), _path);
    }

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Theory]
    [InlineData("ExtendedWaveTable.json")]
    [InlineData("TwoPlayerSimultaneousExtendedWaveTable.json")]
    public void SavingAnExtendedTableWithNoChanges_WritesTheSameFile(string fileName)
    {
        File.Copy(GetShippedPath(fileName), _path, true);

        ExtendedWaveTableViewModel.Load("EXTENDED", _path).Save();

        Assert.Equal(File.ReadAllBytes(GetShippedPath(fileName)), File.ReadAllBytes(_path));
    }

    [Fact]
    public void SavingTheClassicTableWithNoChanges_WritesTheSameFile()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);

        ClassicWaveTableViewModel.Load("CLASSIC", _path).Save();

        Assert.Equal(File.ReadAllBytes(GetShippedPath("ClassicWaveTable.json")), File.ReadAllBytes(_path));
    }

    [Fact]
    public void AChangeToTheClassicTable_IsInTheFileTheGameReads()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);
        var waveTableViewModel = ClassicWaveTableViewModel.Load("CLASSIC", _path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "30";
        waveTableViewModel.RepeatedCount.Text = "10";

        waveTableViewModel.Save();

        var classicWaves = WaveTableFile.Load<ClassicWaves>(_path);
        Assert.Equal(30, classicWaves.GetParameters(3).GruntCount);
        Assert.Equal(10, classicWaves.RepeatedCount);
    }

    [Fact]
    public void AnyClassicWave_CanHaveAnyOfTheArcadesElectrodes_AndNoOther()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);
        var waveTableViewModel = ClassicWaveTableViewModel.Load("CLASSIC", _path);
        foreach (var row in waveTableViewModel.Rows)
            row["ElectrodeType"].Text = "Spiral";

        waveTableViewModel.Save();
        Assert.All(WaveTableFile.Load<ClassicWaves>(_path).Waves, wave => Assert.Equal("Spiral", wave.ElectrodeType.ToString()));

        waveTableViewModel.Rows[0]["ElectrodeType"].Text = "Block";
        Assert.Throws<InvalidOperationException>(waveTableViewModel.Save);
    }

    [Fact]
    public void EveryParameterOfAWave_HasACell()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);

        Assert.Equal(typeof(ExtendedWaveTableRow).GetProperties().Length, waveTableViewModel.Rows[0].Cells.Length);
        Assert.Equal(WaveTableFile.Load<ExtendedWaves>(_path).Waves, waveTableViewModel.Rows.Select(row => row.GetWave()));
    }

    [Fact]
    public void AChange_IsInTheFileTheGameReads()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "99";
        GetCell(waveTableViewModel, 3, "BerzerkSpeak").Checked = false;
        GetCell(waveTableViewModel, 3, "ElectrodeType").Text = "Block";
        waveTableViewModel.RepeatedCount.Text = "10";
        Assert.True(waveTableViewModel.HasUnsavedChanges);

        waveTableViewModel.Save();

        var waveTable = WaveTableFile.Load<ExtendedWaves>(_path);
        Assert.False(waveTableViewModel.HasUnsavedChanges);
        Assert.Equal(99, waveTable.GetParameters(3).GruntCount);
        Assert.False(waveTable.GetParameters(3).BerzerkSpeak);
        Assert.Equal("Block", waveTable.GetParameters(3).ElectrodeType.ToString());
        Assert.Equal(10, waveTable.RepeatedCount);
    }

    [Theory]
    [InlineData("GruntCount", "")]
    [InlineData("GruntCount", "lots")]
    [InlineData("GruntCount", "1.5")]
    [InlineData("GruntCount", "-1")]
    [InlineData("GruntCount", "151")]
    [InlineData("GruntCount", "99999999999")]
    [InlineData("MommyCount", "41")]
    [InlineData("TankShellSpeed", "256")]
    [InlineData("GruntMoveDelay", "0")]
    [InlineData("GruntReserveCount", "1")]
    [InlineData("ElectrodeType", "Bricks")]
    public void AnythingInvalidOrExcessive_CannotBeSaved_AndLeavesTheFileAlone(string parameterName, string text)
    {
        var before = File.ReadAllBytes(_path);
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);

        GetCell(waveTableViewModel, 5, parameterName).Text = text;

        Assert.StartsWith("Wave 5: ", Assert.Single(waveTableViewModel.Problems));
        Assert.Throws<InvalidOperationException>(waveTableViewModel.Save);
        Assert.Equal(before, File.ReadAllBytes(_path));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("48")]
    [InlineData("")]
    [InlineData("x")]
    public void ARepeatedCountThatIsWrong_CannotBeSaved(string text)
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);

        waveTableViewModel.RepeatedCount.Text = text;

        Assert.Single(waveTableViewModel.Problems);
        Assert.True(waveTableViewModel.RepeatedCount.HasErrors);
        Assert.Throws<InvalidOperationException>(waveTableViewModel.Save);
    }

    [Fact]
    public void PuttingAMistakeRight_LetsTheTableBeSaved()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        var cell = GetCell(waveTableViewModel, 5, "GruntCount");

        cell.Text = "9999";
        Assert.True(cell.HasErrors);
        cell.Text = "30";

        Assert.False(cell.HasErrors);
        Assert.Empty(waveTableViewModel.Problems);
        waveTableViewModel.Save();
        Assert.Equal(30, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(5).GruntCount);
    }

    [Fact]
    public void AFamilyThatIsTooBig_MarksEachOfItsNumbers_AndNoOthers()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);

        GetCell(waveTableViewModel, 5, "DaddyCount").Text = "30";

        var markedNames = waveTableViewModel.Rows[4].Cells.Where(cell => cell.HasErrors).Select(cell => cell.Name);
        Assert.Equal(["MommyCount", "DaddyCount", "MikeyCount"], markedNames);
        Assert.Contains("There is only room for 40", Assert.Single(GetCell(waveTableViewModel, 5, "MommyCount").GetErrors(null).Cast<string>()));
    }

    [Fact]
    public void TheTimeLimit_CanOnlyBeChangedInABonusWave()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);

        Assert.All(waveTableViewModel.Rows, row =>
            Assert.Equal(GetCell(waveTableViewModel, row.WaveNumber, "IsBonusWave").Checked, GetCell(waveTableViewModel, row.WaveNumber, "TimeLimitInSeconds").IsEnabled));
        Assert.Contains(waveTableViewModel.Rows, row => GetCell(waveTableViewModel, row.WaveNumber, "TimeLimitInSeconds").IsEnabled);
        Assert.All(waveTableViewModel.Rows.SelectMany(row => row.Cells).Where(cell => cell.Name != "TimeLimitInSeconds"), cell => Assert.True(cell.IsEnabled));
    }

    [Fact]
    public void SwitchingABonusWaveOnAndOff_LetsTheTimeLimitBeChanged_AndPutsItBackToNone()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        var isBonusWave = GetCell(waveTableViewModel, 3, "IsBonusWave");
        var timeLimit = GetCell(waveTableViewModel, 3, "TimeLimitInSeconds");

        isBonusWave.Checked = true;
        Assert.True(timeLimit.IsEnabled);
        timeLimit.Text = "45";
        waveTableViewModel.Save();
        Assert.Equal(45, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(3).TimeLimitInSeconds);

        timeLimit.Text = "lots";
        isBonusWave.Checked = false;
        Assert.False(timeLimit.IsEnabled);
        Assert.Empty(waveTableViewModel.Problems);
        waveTableViewModel.Save();
        Assert.Equal(0, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(3).TimeLimitInSeconds);
    }

    [Fact]
    public void PastingAWave_ChangesEverythingButItsNumber_InTheFileTheGameReads()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        var copiedWaveRow = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[4]);

        waveTableViewModel.Paste(copiedWaveRow, waveTableViewModel.Rows[8]);
        Assert.True(waveTableViewModel.HasUnsavedChanges);
        waveTableViewModel.Save();

        var extendedWaves = WaveTableFile.Load<ExtendedWaves>(_path);
        Assert.Equal(extendedWaves.Waves[4] with { WaveNumber = 9 }, extendedWaves.Waves[8]);
        Assert.Equal(5, extendedWaves.Waves[4].WaveNumber);
    }

    [Fact]
    public void PastingABonusWaveOverAnother_AndBack_BringsItsTimeLimit()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        var ordinaryWave = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[2]);
        GetCell(waveTableViewModel, 2, "IsBonusWave").Checked = true;
        GetCell(waveTableViewModel, 2, "TimeLimitInSeconds").Text = "45";
        var bonusWave = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[1]);
        var timeLimit = GetCell(waveTableViewModel, 3, "TimeLimitInSeconds");

        waveTableViewModel.Paste(bonusWave, waveTableViewModel.Rows[2]);
        Assert.Equal("45", timeLimit.Text);
        Assert.True(timeLimit.IsEnabled);

        waveTableViewModel.Paste(ordinaryWave, waveTableViewModel.Rows[2]);
        Assert.Equal("0", timeLimit.Text);
        Assert.False(timeLimit.IsEnabled);
    }

    [Fact]
    public void ACopiedWave_StaysAsItWasWhenItWasCopied()
    {
        var waveTableViewModel = ExtendedWaveTableViewModel.Load("EXTENDED", _path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "21";
        var copiedWaveRow = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[2]);

        GetCell(waveTableViewModel, 3, "GruntCount").Text = "22";
        waveTableViewModel.Paste(copiedWaveRow, waveTableViewModel.Rows[3]);

        Assert.Equal("21", GetCell(waveTableViewModel, 4, "GruntCount").Text);
    }

    [Fact]
    public void AWave_CanOnlyBePastedIntoTheTableItWasCopiedFrom()
    {
        var waveTables = WaveTableFolderViewModel.Load(Path.Combine(AppContext.BaseDirectory, "Waves")).WaveTables;

        foreach (var source in waveTables)
        {
            var copiedWaveRow = source.CreateCopy(source.Rows[4]);
            Assert.True(source.IsFromThisTable(copiedWaveRow));
            Assert.All(waveTables.Where(waveTable => waveTable != source), waveTable =>
            {
                Assert.False(waveTable.IsFromThisTable(copiedWaveRow));
                Assert.Throws<InvalidOperationException>(() => waveTable.Paste(copiedWaveRow, waveTable.Rows[8]));
                Assert.False(waveTable.HasUnsavedChanges);
            });
        }
    }

    [Fact]
    public void AFileTheGameWouldRefuse_CannotBeLoaded()
    {
        File.WriteAllText(_path, "{ }");

        Assert.Throws<PersistenceException>(() => ExtendedWaveTableViewModel.Load("EXTENDED", _path));
    }

    private static WaveCellViewModel GetCell(WaveTableViewModel waveTableViewModel, int waveNumber, string parameterName)
    {
        return waveTableViewModel.Rows[waveNumber - 1].Cells.Single(cell => cell.Name == parameterName);
    }

    private static string GetShippedPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Waves", fileName);
    }
}
