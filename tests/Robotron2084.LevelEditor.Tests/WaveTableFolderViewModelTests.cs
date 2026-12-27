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
        foreach (var path in Directory.GetFiles(EditorTables.ShippedFolderPath))
            File.Copy(path, Path.Combine(_folderPath, Path.GetFileName(path)));
    }

    public void Dispose()
    {
        Directory.Delete(_folderPath, true);
    }

    [Fact]
    public void EachTableThatCanBePlayed_HasItsOwnTab()
    {
        var waveTables = EditorTables.LoadFolder(_folderPath).WaveTables;

        Assert.Equal(["ClassicWaveTable.json", "ExtendedWaveTable.json", "TwoPlayerSimultaneousExtendedWaveTable.json"],
            waveTables.Select(waveTable => Path.GetFileName(waveTable.FilePath)));
        Assert.Equal(
            ["CLASSIC: one player / two player alternate", "EXTENDED: one player / two player alternate", "EXTENDED: two player simultaneous"],
            waveTables.Select(waveTable => waveTable.Title));
    }

    [Fact]
    public void Saving_WritesEveryChangedTable_AndNoOther()
    {
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        File.Delete(GetPath(WaveTableFileNames.Extended));
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeGrunts(waveTableFolderViewModel, 2, "17");
        Assert.True(waveTableFolderViewModel.HasUnsavedChanges());

        waveTableFolderViewModel.Save();

        Assert.False(waveTableFolderViewModel.HasUnsavedChanges());
        Assert.Equal(16, WaveTableFile.Load<ClassicWaves>(GetPath(WaveTableFileNames.Classic)).GetParameters(1).GruntCount);
        Assert.Equal(17, WaveTableFile.Load<ExtendedWaves>(GetPath(WaveTableFileNames.TwoPlayerSimultaneousExtended)).GetParameters(1).GruntCount);
        Assert.False(File.Exists(GetPath(WaveTableFileNames.Extended)));
    }

    [Fact]
    public void AMistakeInOneTable_StopsAllOfThemBeingSaved()
    {
        var before = File.ReadAllBytes(GetPath(WaveTableFileNames.Classic));
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeGrunts(waveTableFolderViewModel, 2, "151");

        Assert.Equal("EXTENDED: two player simultaneous: Wave 1: GruntCount is 151. It must be from 0 to 150.",
            Assert.Single(waveTableFolderViewModel.GetProblems()));
        Assert.Throws<InvalidOperationException>(waveTableFolderViewModel.Save);
        Assert.Equal(before, File.ReadAllBytes(GetPath(WaveTableFileNames.Classic)));
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void AFileThatCannotBeWritten_StopsAllOfThemBeingSaved_AndKeepsTheChanges(string lockedFileName)
    {
        var before = ReadFolder();
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        for (var i = 0; i < 3; i++)
            ChangeGrunts(waveTableFolderViewModel, i, "16");

        using (new FileStream(GetPath(lockedFileName), FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.Contains(lockedFileName, Assert.Throws<PersistenceException>(waveTableFolderViewModel.Save).Message);

        Assert.Equal(before, ReadFolder());
        Assert.All(waveTableFolderViewModel.WaveTables, waveTable => Assert.True(waveTable.HasUnsavedChanges));

        waveTableFolderViewModel.Save();
        Assert.False(waveTableFolderViewModel.HasUnsavedChanges());
        Assert.All(before.Zip(ReadFolder()), pair => Assert.NotEqual(pair.First, pair.Second));
    }

    [Fact]
    public void AFileThatAnotherProgramChanged_IsNotSavedOver_UntilThatIsAccepted()
    {
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeGrunts(waveTableFolderViewModel, 1, "17");
        ChangeOutside(WaveTableFileNames.Extended);
        var before = ReadFolder();

        Assert.Equal([GetPath(WaveTableFileNames.Extended)], waveTableFolderViewModel.GetPathsChangedOutside());
        Assert.Contains(WaveTableFileNames.Extended, Assert.Throws<PersistenceException>(waveTableFolderViewModel.Save).Message);
        Assert.Equal(before, ReadFolder());
        Assert.True(waveTableFolderViewModel.HasUnsavedChanges());

        waveTableFolderViewModel.AcceptOutsideChanges();
        Assert.Empty(waveTableFolderViewModel.GetPathsChangedOutside());
        waveTableFolderViewModel.Save();
        Assert.Equal(17, WaveTableFile.Load<ExtendedWaves>(GetPath(WaveTableFileNames.Extended)).GetParameters(1).GruntCount);
    }

    [Fact]
    public void AFileThatWasDeletedOutside_CountsAsChanged()
    {
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        File.Delete(GetPath(WaveTableFileNames.Classic));

        Assert.Throws<PersistenceException>(waveTableFolderViewModel.Save);
        Assert.False(File.Exists(GetPath(WaveTableFileNames.Classic)));
    }

    [Fact]
    public void AnOutsideChange_ToATableThatIsNotBeingSaved_OrThatChangesNothing_IsNoTrouble()
    {
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        ChangeOutside(WaveTableFileNames.Extended);
        File.WriteAllBytes(GetPath(WaveTableFileNames.Classic), File.ReadAllBytes(GetPath(WaveTableFileNames.Classic)));

        Assert.Empty(waveTableFolderViewModel.GetPathsChangedOutside());
        waveTableFolderViewModel.Save();
    }

    [Fact]
    public void SavingTwice_DoesNotTakeTheFirstSaveForAnOutsideChange()
    {
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        ChangeGrunts(waveTableFolderViewModel, 0, "16");
        waveTableFolderViewModel.Save();
        ChangeGrunts(waveTableFolderViewModel, 0, "17");

        waveTableFolderViewModel.Save();
        Assert.Equal(17, WaveTableFile.Load<ClassicWaves>(GetPath(WaveTableFileNames.Classic)).GetParameters(1).GruntCount);

        ChangeGrunts(waveTableFolderViewModel, 0, "18");
        ChangeOutside(WaveTableFileNames.Classic);
        Assert.Throws<PersistenceException>(waveTableFolderViewModel.Save);
    }

    [Fact]
    public void OnlyTheTablesAskedFor_AreLoaded()
    {
        WaveTableDefinition waveTableDefinition = new("MINE", WaveTableFileNames.Extended, ExtendedWaveTableViewModel.Load);

        var waveTableFolderViewModel = WaveTableFolderViewModel.Load(_folderPath, [waveTableDefinition], new WaveTableRepository());

        Assert.Equal("MINE", Assert.Single(waveTableFolderViewModel.WaveTables).Title);
    }

    [Fact]
    public void TheSameFolderWrittenAnotherWay_IsTheSameTable()
    {
        var waveTable = EditorTables.LoadFolder(_folderPath).WaveTables[0];
        var sameWaveTable = EditorTables.LoadFolder(Path.Combine(_folderPath, "..", Path.GetFileName(_folderPath)).Replace('\\', '/')).WaveTables[0];

        Assert.Null(sameWaveTable.GetPasteProblem(waveTable.CreateCopy([waveTable.Rows[4]]), [sameWaveTable.Rows[8]]));
    }

    [Fact]
    public void AFolderWithoutOneOfTheFiles_CannotBeLoaded()
    {
        File.Delete(GetPath(WaveTableFileNames.TwoPlayerSimultaneousExtended));

        var exception = Assert.Throws<PersistenceException>(() => EditorTables.LoadFolder(_folderPath));

        Assert.Contains(WaveTableFileNames.TwoPlayerSimultaneousExtended, exception.Message);
    }

    private static void ChangeGrunts(WaveTableFolderViewModel waveTableFolderViewModel, int tableIndex, string text)
    {
        waveTableFolderViewModel.WaveTables[tableIndex].Rows[0].Cells.Single(cell => cell.Name == "GruntCount").Text = text;
    }

    /// <summary>Changes a file as another program would.</summary>
    private void ChangeOutside(string fileName)
    {
        File.AppendAllText(GetPath(fileName), " ");
    }

    /// <summary>Gets the names and the contents of everything in the folder, so that a file left behind is noticed too.</summary>
    private string[] ReadFolder()
    {
        return [.. Directory.GetFiles(_folderPath).Order().Select(path => $"{path}: {File.ReadAllText(path)}")];
    }

    private string GetPath(string fileName)
    {
        return Path.Combine(_folderPath, fileName);
    }
}
