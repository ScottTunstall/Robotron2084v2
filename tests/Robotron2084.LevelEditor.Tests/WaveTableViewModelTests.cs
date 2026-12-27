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
    [InlineData("ClassicWaveTable.json")]
    [InlineData("ExtendedWaveTable.json")]
    [InlineData("TwoPlayerSimultaneousExtendedWaveTable.json")]
    public void SavingWithNoChanges_WritesTheSameFile(string fileName)
    {
        File.Copy(GetShippedPath(fileName), _path, true);

        WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Get(fileName)).Save();

        Assert.Equal(File.ReadAllBytes(GetShippedPath(fileName)), File.ReadAllBytes(_path));
    }

    [Fact]
    public void EveryParameterOfAWave_HasACell()
    {
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);

        Assert.Equal(typeof(WaveTableRow).GetProperties().Length, waveTableViewModel.Rows[0].Cells.Length);
        Assert.Equal(WaveTableFile.Load(_path, WaveTableFormat.Extended).Waves, waveTableViewModel.Rows.Select(row => row.GetWaveTableRow()));
    }

    [Fact]
    public void AChange_IsInTheFileTheGameReads()
    {
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "99";
        GetCell(waveTableViewModel, 3, "GorfSpeak").Checked = true;
        GetCell(waveTableViewModel, 3, "ElectrodeType").Text = "Block";
        waveTableViewModel.RepeatedCount.Text = "10";
        waveTableViewModel.WholeFamilyRescuesForBonusWave.Text = "";
        Assert.True(waveTableViewModel.HasUnsavedChanges);

        waveTableViewModel.Save();

        var waveTable = WaveTableFile.Load(_path, WaveTableFormat.Extended);
        Assert.False(waveTableViewModel.HasUnsavedChanges);
        Assert.Equal(99, waveTable.GetParameters(3).GruntCount);
        Assert.True(waveTable.GetParameters(3).GorfSpeak);
        Assert.Equal("Block", waveTable.GetParameters(3).ElectrodeType.ToString());
        Assert.Equal(10, waveTable.RepeatedCount);
        Assert.Null(waveTable.WholeFamilyRescuesForBonusWave);
    }

    [Theory]
    [InlineData("GruntCount", "")]
    [InlineData("GruntCount", "lots")]
    [InlineData("GruntCount", "1.5")]
    [InlineData("GruntCount", "-1")]
    [InlineData("GruntCount", "151")]
    [InlineData("GruntCount", "99999999999")]
    [InlineData("MommyCount", "41")]
    [InlineData("ShellSpeed", "256")]
    [InlineData("GruntMoveDelay", "0")]
    [InlineData("GruntReserveCount", "1")]
    [InlineData("ElectrodeType", "Bricks")]
    public void AnythingInvalidOrExcessive_CannotBeSaved_AndLeavesTheFileAlone(string parameterName, string text)
    {
        var before = File.ReadAllBytes(_path);
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);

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
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);

        waveTableViewModel.RepeatedCount.Text = text;

        Assert.Single(waveTableViewModel.Problems);
        Assert.True(waveTableViewModel.RepeatedCount.HasErrors);
        Assert.Throws<InvalidOperationException>(waveTableViewModel.Save);
    }

    [Fact]
    public void PuttingAMistakeRight_LetsTheTableBeSaved()
    {
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);
        var cell = GetCell(waveTableViewModel, 5, "GruntCount");

        cell.Text = "9999";
        Assert.True(cell.HasErrors);
        cell.Text = "30";

        Assert.False(cell.HasErrors);
        Assert.Empty(waveTableViewModel.Problems);
        waveTableViewModel.Save();
        Assert.Equal(30, WaveTableFile.Load(_path, WaveTableFormat.Extended).GetParameters(5).GruntCount);
    }

    [Fact]
    public void AFamilyThatIsTooBig_MarksEachOfItsNumbers_AndNoOthers()
    {
        var waveTableViewModel = WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended);

        GetCell(waveTableViewModel, 5, "DaddyCount").Text = "30";

        var markedNames = waveTableViewModel.Rows[4].Cells.Where(cell => cell.HasErrors).Select(cell => cell.Name);
        Assert.Equal(["MommyCount", "DaddyCount", "MikeyCount"], markedNames);
        Assert.Contains("There is only room for 40", Assert.Single(GetCell(waveTableViewModel, 5, "MommyCount").GetErrors(null).Cast<string>()));
    }

    [Fact]
    public void AFileTheGameWouldRefuse_CannotBeLoaded()
    {
        File.WriteAllText(_path, "{ }");

        Assert.Throws<PersistenceException>(() => WaveTableViewModel.Load("EXTENDED", _path, WaveTableFormat.Extended));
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
