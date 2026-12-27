using System.IO;
using Robotron2084.Persistence;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The tables that can be played are loaded and saved together, and one with something wrong stops all of them being saved.</summary>
public sealed class WaveTableFolderViewModelTests : IDisposable
{
    private readonly string _folderPath = Path.Combine(Path.GetTempPath(), $"robotron-editor-{Guid.NewGuid():N}");

    public WaveTableFolderViewModelTests()
    {
        Directory.CreateDirectory(_folderPath);
        foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Waves")))
            File.Copy(path, Path.Combine(_folderPath, Path.GetFileName(path)));
    }

    public void Dispose()
    {
        Directory.Delete(_folderPath, true);
    }

    [Fact]
    public void EachTableThatCanBePlayed_HasItsOwnTab()
    {
        var waveTables = WaveTableFolderViewModel.Load(_folderPath).WaveTables;

        Assert.Equal(["ClassicWaveTable.json", "ExtendedWaveTable.json", "TwoPlayerSimultaneousExtendedWaveTable.json"],
            waveTables.Select(waveTable => Path.GetFileName(waveTable.FilePath)));
        Assert.Equal(
            ["CLASSIC: one player / two player alternate", "EXTENDED: one player / two player alternate", "EXTENDED: two player simultaneous"],
            waveTables.Select(waveTable => waveTable.Title));
    }

    [Fact]
    public void Saving_WritesEveryChangedTable_AndNoOther()
    {
        var waveTableFolderViewModel = WaveTableFolderViewModel.Load(_folderPath);
        File.Delete(GetPath(WaveTableFileNames.Extended));
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeGrunts(waveTableFolderViewModel, 2, "17");
        Assert.True(waveTableFolderViewModel.HasUnsavedChanges());

        waveTableFolderViewModel.Save();

        Assert.False(waveTableFolderViewModel.HasUnsavedChanges());
        Assert.Equal(16, WaveTableFile.Load(GetPath(WaveTableFileNames.Classic), WaveTableFormat.Classic).GetParameters(1).GruntCount);
        Assert.Equal(17, WaveTableFile.Load(GetPath(WaveTableFileNames.TwoPlayerSimultaneousExtended), WaveTableFormat.Extended).GetParameters(1).GruntCount);
        Assert.False(File.Exists(GetPath(WaveTableFileNames.Extended)));
    }

    [Fact]
    public void AMistakeInOneTable_StopsAllOfThemBeingSaved()
    {
        var before = File.ReadAllBytes(GetPath(WaveTableFileNames.Classic));
        var waveTableFolderViewModel = WaveTableFolderViewModel.Load(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeGrunts(waveTableFolderViewModel, 2, "151");

        Assert.Equal("EXTENDED: two player simultaneous: Wave 1: GruntCount is 151. It must be from 0 to 150.",
            Assert.Single(waveTableFolderViewModel.GetProblems()));
        Assert.Throws<InvalidOperationException>(waveTableFolderViewModel.Save);
        Assert.Equal(before, File.ReadAllBytes(GetPath(WaveTableFileNames.Classic)));
    }

    [Fact]
    public void AFolderWithoutOneOfTheFiles_CannotBeLoaded()
    {
        File.Delete(GetPath(WaveTableFileNames.TwoPlayerSimultaneousExtended));

        var exception = Assert.Throws<PersistenceException>(() => WaveTableFolderViewModel.Load(_folderPath));

        Assert.Contains(WaveTableFileNames.TwoPlayerSimultaneousExtended, exception.Message);
    }

    private static void ChangeGrunts(WaveTableFolderViewModel waveTableFolderViewModel, int tableIndex, string text)
    {
        waveTableFolderViewModel.WaveTables[tableIndex].Rows[0].Cells.Single(cell => cell.Name == "GruntCount").Text = text;
    }

    private string GetPath(string fileName)
    {
        return Path.Combine(_folderPath, fileName);
    }
}
