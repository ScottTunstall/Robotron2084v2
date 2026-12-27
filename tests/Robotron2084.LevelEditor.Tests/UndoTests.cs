using System.Collections.Immutable;
using System.IO;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Every change since the tables were loaded can be undone and redone, in the order they were made, whichever table they were in.</summary>
public sealed class UndoTests : IDisposable
{
    private const int ClassicIndex = 0;
    private const int ExtendedIndex = 1;
    private const int SimultaneousIndex = 2;

    /// <summary>A wave that is a bonus wave with a time limit in the tables that come with the game.</summary>
    private const int BonusRowIndex = 7;

    /// <summary>Every kind of change there is, by name. Each is given the number of the round it is made in, so that it does something new in every round.</summary>
    private static readonly OrderedDictionary<string, Action<WaveTableFolderViewModel, int>> ChangeKinds = new()
    {
        ["A number in CLASSIC"] = (folder, round) => folder.WaveTables[ClassicIndex].Rows[0]["GruntCount"].Text = $"{30 + round}",
        ["A number in EXTENDED"] = (folder, round) => folder.WaveTables[ExtendedIndex].Rows[1]["HulkCount"].Text = $"{10 + round}",
        ["A number in EXTENDED for two players"] = (folder, round) => folder.WaveTables[SimultaneousIndex].Rows[2]["MommyCount"].Text = $"{5 + round}",
        ["An electrode type in CLASSIC"] = (folder, round) => folder.WaveTables[ClassicIndex].Rows[0]["ElectrodeType"].Text = $"{ClassicElectrodeType.Triangle + round}",
        ["An electrode type in EXTENDED"] = (folder, round) => folder.WaveTables[ExtendedIndex].Rows[0]["ElectrodeType"].Text = $"{ExtendedElectrodeType.Triangle + round}",
        ["A tick box"] = (folder, _) => Switch(folder.WaveTables[ExtendedIndex].Rows[0]["BerzerkSpeak"]),
        ["The tick that allows a time limit"] = (folder, _) => folder.WaveTables[SimultaneousIndex].Rows[0]["IsBonusWave"].Checked = true,
        ["A time limit"] = (folder, round) => folder.WaveTables[SimultaneousIndex].Rows[BonusRowIndex]["TimeLimitInSeconds"].Text = $"{40 + round}",
        ["The number of waves to repeat"] = TypeRepeatedCount,
        ["Everything in a dialog"] = ChangeInDialog,
        ["One row pasted"] = (folder, round) => Paste(folder.WaveTables[ClassicIndex], 5 + round, 1, 25),
        ["Several rows pasted"] = (folder, round) => Paste(folder.WaveTables[ExtendedIndex], 2 + round, 4, 30),
        ["Rows pasted from a spreadsheet"] = PasteFromSpreadsheet,
        ["The tick off a bonus wave"] = (folder, _) => folder.WaveTables[ExtendedIndex].Rows[BonusRowIndex]["IsBonusWave"].Checked = false,
        ["Something that is not a number"] = (folder, round) => folder.WaveTables[SimultaneousIndex].Rows[3]["BrainCount"].Text = $"lots{round}",
        ["A number that is too big"] = (folder, round) => folder.WaveTables[ClassicIndex].Rows[3]["BrainCount"].Text = $"{900 + round}",
        ["One table reset"] = (folder, _) => folder.ResetToDefaults([WaveTableCatalog.PlayableTables[ClassicIndex]]),
        ["Every table reset"] = (folder, _) => folder.ResetToDefaults(WaveTableCatalog.PlayableTables)
    };

    private readonly string _folderPath = Path.Combine(Path.GetTempPath(), $"robotron-editor-{Guid.NewGuid():N}");
    private readonly WaveTableFolderViewModel _waveTableFolderViewModel;

    public UndoTests()
    {
        Directory.CreateDirectory(_folderPath);
        foreach (var path in Directory.GetFiles(EditorTables.ShippedFolderPath))
            File.Copy(path, Path.Combine(_folderPath, Path.GetFileName(path)));

        _waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
    }

    public void Dispose()
    {
        Directory.Delete(_folderPath, true);
    }

    [Fact]
    public void WithNoChanges_ThereIsNothingToUndoOrRedo()
    {
        Assert.False(_waveTableFolderViewModel.CanUndo);
        Assert.False(_waveTableFolderViewModel.CanRedo);
        Assert.Throws<InvalidOperationException>(() => _waveTableFolderViewModel.Undo());
        Assert.Throws<InvalidOperationException>(() => _waveTableFolderViewModel.Redo());
    }

    [Fact]
    public void EveryChange_IsUndoneOneByOne_ThenRedone_HoweverManyThereAre()
    {
        const int changeCount = 300;
        List<string> screens = [GetScreen()];
        for (var i = 1; i <= changeCount; i++)
        {
            GetCell(i % 3, "GruntCount", i % 7).Text = $"{i}";
            screens.Add(GetScreen());
        }

        for (var i = changeCount - 1; i >= 0; i--)
        {
            _waveTableFolderViewModel.Undo();
            Assert.Equal(screens[i], GetScreen());
        }

        Assert.False(_waveTableFolderViewModel.CanUndo);
        Assert.False(_waveTableFolderViewModel.HasUnsavedChanges());
        for (var i = 1; i <= changeCount; i++)
        {
            _waveTableFolderViewModel.Redo();
            Assert.Equal(screens[i], GetScreen());
        }

        Assert.False(_waveTableFolderViewModel.CanRedo);
    }

    public static TheoryData<string> GetChangeKindNames()
    {
        return [.. ChangeKinds.Keys];
    }

    [Theory]
    [MemberData(nameof(GetChangeKindNames))]
    public void EachKindOfChange_IsUndoneAndRedoneInOneStep(string changeKindName)
    {
        ChangeEveryTable();
        var before = GetScreen();

        ChangeKinds[changeKindName](_waveTableFolderViewModel, 0);
        var after = GetScreen();
        Assert.NotEqual(before, after);

        _waveTableFolderViewModel.Undo();
        Assert.Equal(before, GetScreen());
        _waveTableFolderViewModel.Redo();
        Assert.Equal(after, GetScreen());
        Assert.False(_waveTableFolderViewModel.CanRedo);
    }

    [Fact]
    public void AChainOfEveryKindOfChange_IsUndoneStepByStep_ThenRedone()
    {
        var screens = MakeChain(3);

        for (var i = screens.Count - 2; i >= 0; i--)
        {
            _waveTableFolderViewModel.Undo();
            Assert.Equal(screens[i], GetScreen());
        }

        Assert.False(_waveTableFolderViewModel.CanUndo);
        foreach (var screen in screens.Skip(1))
        {
            _waveTableFolderViewModel.Redo();
            Assert.Equal(screen, GetScreen());
        }

        Assert.False(_waveTableFolderViewModel.CanRedo);
    }

    [Fact]
    public void GoingBackAndForthInAChain_ThenChangingSomethingElse_LeavesTheEarlierChangesToUndo()
    {
        const int back = 25;
        const int forward = 10;
        var screens = MakeChain(2);
        var place = screens.Count - 1 - back + forward;
        Repeat(back, () => _waveTableFolderViewModel.Undo());
        Repeat(forward, () => _waveTableFolderViewModel.Redo());
        Assert.Equal(screens[place], GetScreen());

        GetCell(SimultaneousIndex, "DaddyCount", 40).Text = "7";
        Assert.False(_waveTableFolderViewModel.CanRedo);

        for (var i = place; i >= 0; i--)
        {
            _waveTableFolderViewModel.Undo();
            Assert.Equal(screens[i], GetScreen());
        }

        Assert.False(_waveTableFolderViewModel.CanUndo);
    }

    [Fact]
    public void AChangeAfterUndoing_LeavesNothingToRedo()
    {
        GetCell(ClassicIndex, "GruntCount").Text = "16";
        GetCell(ClassicIndex, "GruntCount").Text = "17";
        _waveTableFolderViewModel.Undo();

        GetCell(ExtendedIndex, "HulkCount").Text = "9";

        Assert.False(_waveTableFolderViewModel.CanRedo);
        _waveTableFolderViewModel.Undo();
        Assert.Equal("16", GetCell(ClassicIndex, "GruntCount").Text);
        Assert.True(_waveTableFolderViewModel.CanUndo);
    }

    [Fact]
    public void AMistake_CanBeUndone()
    {
        GetCell(ClassicIndex, "GruntCount").Text = "lots";
        Assert.NotEmpty(_waveTableFolderViewModel.GetProblems());

        _waveTableFolderViewModel.Undo();

        Assert.Empty(_waveTableFolderViewModel.GetProblems());
    }

    [Fact]
    public void PastingSeveralRows_IsOneChange()
    {
        var before = GetScreen();
        var waveTable = _waveTableFolderViewModel.WaveTables[ExtendedIndex];

        waveTable.Paste(waveTable.CreateCopy(waveTable.Rows[..5]), [waveTable.Rows[20]]);
        var after = GetScreen();

        AssertIsOneChange(before, after);
    }

    [Fact]
    public void EverythingChangedInADialog_IsOneChange()
    {
        var before = GetScreen();
        var row = _waveTableFolderViewModel.WaveTables[ExtendedIndex].Rows[3];
        var editedRow = row.CreateCopy();
        editedRow["GruntCount"].Text = "40";
        editedRow["IsBonusWave"].Checked = true;
        editedRow["TimeLimitInSeconds"].Text = "45";
        Assert.False(_waveTableFolderViewModel.CanUndo);

        row.SetTexts(editedRow.GetTexts());
        var after = GetScreen();

        AssertIsOneChange(before, after);
    }

    [Fact]
    public void TakingTheTickOffABonusWave_IsOneChange_WithTheTimeLimitItPutsBack()
    {
        GetCell(ExtendedIndex, "IsBonusWave").Checked = true;
        GetCell(ExtendedIndex, "TimeLimitInSeconds").Text = "45";
        var before = GetScreen();

        GetCell(ExtendedIndex, "IsBonusWave").Checked = false;
        Assert.Equal("0", GetCell(ExtendedIndex, "TimeLimitInSeconds").Text);

        _waveTableFolderViewModel.Undo();
        Assert.Equal(before, GetScreen());
        Assert.Equal("45", GetCell(ExtendedIndex, "TimeLimitInSeconds").Text);
        Assert.True(GetCell(ExtendedIndex, "TimeLimitInSeconds").IsEnabled);
    }

    [Fact]
    public void ATimeLimitThatWasAlreadyInAnOrdinaryWave_IsStillThere_AfterItsTickIsUndone()
    {
        var path = Path.Combine(_folderPath, WaveTableFileNames.Extended);
        var waves = WaveTableFile.Load<ExtendedWaves>(path);
        WaveTableFile.Save(path, new ExtendedWaves([waves.Waves[0] with { TimeLimitInSeconds = 30 }, .. waves.Waves.Skip(1)], waves.RepeatedCount));
        var waveTableFolderViewModel = EditorTables.LoadFolder(_folderPath);
        var row = waveTableFolderViewModel.WaveTables[ExtendedIndex].Rows[0];

        row["IsBonusWave"].Checked = true;
        waveTableFolderViewModel.Undo();

        Assert.False(row["IsBonusWave"].Checked);
        Assert.Equal("30", row["TimeLimitInSeconds"].Text);
        Assert.False(waveTableFolderViewModel.HasUnsavedChanges());
    }

    [Fact]
    public void ASavedChange_CanStillBeUndone_AndThenIsNotWhatIsInTheFile()
    {
        GetCell(ClassicIndex, "GruntCount").Text = "16";
        _waveTableFolderViewModel.Save();

        _waveTableFolderViewModel.Undo();
        Assert.Equal("15", GetCell(ClassicIndex, "GruntCount").Text);
        Assert.True(_waveTableFolderViewModel.HasUnsavedChanges());

        _waveTableFolderViewModel.Redo();
        Assert.False(_waveTableFolderViewModel.HasUnsavedChanges());

        _waveTableFolderViewModel.Undo();
        _waveTableFolderViewModel.Save();
        Assert.Equal(15, LoadClassic().GetParameters(1).GruntCount);
    }

    [Fact]
    public void ResettingToTheDefaults_IsOneChange_AndTheOnesBeforeItCanStillBeUndone()
    {
        GetCell(ClassicIndex, "GruntCount").Text = "16";
        _waveTableFolderViewModel.Save();
        GetCell(ClassicIndex, "GruntCount").Text = "17";
        GetCell(SimultaneousIndex, "GruntCount").Text = "18";
        var before = GetScreen();

        _waveTableFolderViewModel.ResetToDefaults(WaveTableCatalog.PlayableTables);
        var after = GetScreen();
        Assert.False(_waveTableFolderViewModel.HasUnsavedChanges());

        Assert.Null(_waveTableFolderViewModel.Undo());
        Assert.Equal(before, GetScreen());
        Assert.Equal([true, false, true], _waveTableFolderViewModel.WaveTables.Select(waveTable => waveTable.HasUnsavedChanges));
        Assert.Equal(15, LoadClassic().GetParameters(1).GruntCount);

        _waveTableFolderViewModel.Redo();
        Assert.Equal(after, GetScreen());
        Assert.False(_waveTableFolderViewModel.HasUnsavedChanges());

        for (var i = 0; i < 3; i++)
            _waveTableFolderViewModel.Undo();

        Assert.Equal("16", GetCell(ClassicIndex, "GruntCount").Text);
        _waveTableFolderViewModel.Save();
        Assert.Equal(16, LoadClassic().GetParameters(1).GruntCount);
    }

    [Fact]
    public void AfterAResetIsUndone_TheTableCanBeChanged_AndThatCanBeUndone()
    {
        GetCell(ClassicIndex, "GruntCount").Text = "16";
        _waveTableFolderViewModel.ResetToDefaults([WaveTableCatalog.PlayableTables[ClassicIndex]]);
        Assert.Equal(new ChangedPlace(ClassicIndex, null, null), _waveTableFolderViewModel.Undo());

        GetCell(ClassicIndex, "GruntCount").Text = "20";
        _waveTableFolderViewModel.Undo();

        Assert.Equal("16", GetCell(ClassicIndex, "GruntCount").Text);
    }

    [Fact]
    public void TypingTheNumberOfWavesToRepeat_IsOneChange_UntilTheTypingIsFinished()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[ClassicIndex];
        waveTable.RepeatedCount.Text = "1";
        waveTable.RepeatedCount.Text = "15";
        waveTable.FinishTyping();
        waveTable.RepeatedCount.Text = "1";
        waveTable.RepeatedCount.Text = "12";

        Assert.Equal(new ChangedPlace(ClassicIndex, null, null), _waveTableFolderViewModel.Undo());
        Assert.Equal("15", waveTable.RepeatedCount.Text);
        _waveTableFolderViewModel.Undo();
        Assert.Equal("20", waveTable.RepeatedCount.Text);
        Assert.False(_waveTableFolderViewModel.CanUndo);
    }

    [Fact]
    public void TypingBackWhatWasThere_LeavesNothingToUndo()
    {
        var repeatedCount = _waveTableFolderViewModel.WaveTables[ClassicIndex].RepeatedCount;

        repeatedCount.Text = "2";
        repeatedCount.Text = "20";

        Assert.False(_waveTableFolderViewModel.CanUndo);
        Assert.False(_waveTableFolderViewModel.HasUnsavedChanges());
    }

    [Fact]
    public void Undoing_SaysWhereTheChangeWas()
    {
        GetCell(SimultaneousIndex, "HulkCount", 12).Text = "9";
        GetCell(ClassicIndex, "BrainCount", 4).Text = "3";

        Assert.Equal(new ChangedPlace(ClassicIndex, _waveTableFolderViewModel.WaveTables[ClassicIndex].Rows[4], "BrainCount"), _waveTableFolderViewModel.Undo());
        var changedPlace = new ChangedPlace(SimultaneousIndex, _waveTableFolderViewModel.WaveTables[SimultaneousIndex].Rows[12], "HulkCount");
        Assert.Equal(changedPlace, _waveTableFolderViewModel.Undo());
        Assert.Equal(changedPlace, _waveTableFolderViewModel.Redo());
    }

    /// <summary>Makes every kind of change, one after another, saving whenever nothing is wrong.</summary>
    /// <param name="roundCount">How many times to go through them all.</param>
    /// <returns>What was on the screen at the start, and after each change.</returns>
    private List<string> MakeChain(int roundCount)
    {
        List<string> screens = [GetScreen()];
        var savedCount = 0;
        for (var round = 0; round < roundCount; round++)
        {
            foreach (var (name, change) in ChangeKinds)
            {
                change(_waveTableFolderViewModel, round);
                screens.Add(GetScreen());
                Assert.True(screens[^1] != screens[^2], $"\"{name}\" changed nothing in round {round}.");
                if (_waveTableFolderViewModel.GetProblems().Count > 0)
                    continue;

                _waveTableFolderViewModel.Save();
                savedCount++;
            }
        }

        Assert.InRange(savedCount, roundCount, screens.Count);
        return screens;
    }

    /// <summary>Changes a wave in every table, so that putting any of them back to its defaults does something.</summary>
    private void ChangeEveryTable()
    {
        for (var i = 0; i < 3; i++)
            GetCell(i, "MikeyCount", 10).Text = "9";
    }

    private static void Switch(WaveCellViewModel cell)
    {
        cell.Checked = !cell.Checked;
    }

    /// <summary>Types a number of waves to repeat, a key at a time.</summary>
    private static void TypeRepeatedCount(WaveTableFolderViewModel waveTableFolderViewModel, int round)
    {
        var waveTable = waveTableFolderViewModel.WaveTables[ExtendedIndex];
        waveTable.RepeatedCount.Text = "1";
        waveTable.RepeatedCount.Text = $"1{round}";
        waveTable.FinishTyping();
    }

    /// <summary>Changes several values of a wave as its dialog does: in a copy, and then all at once.</summary>
    private static void ChangeInDialog(WaveTableFolderViewModel waveTableFolderViewModel, int round)
    {
        var row = waveTableFolderViewModel.WaveTables[ExtendedIndex].Rows[3];
        var editedRow = row.CreateCopy();
        editedRow["GruntCount"].Text = $"{40 + round}";
        editedRow["ElectrodeType"].Text = $"{ExtendedElectrodeType.Star + round}";
        editedRow["IsBonusWave"].Checked = true;
        editedRow["TimeLimitInSeconds"].Text = $"{45 + round}";
        row.SetTexts(editedRow.GetTexts());
    }

    private static void Paste(WaveTableViewModel waveTable, int copiedIndex, int copiedCount, int pastedIndex)
    {
        waveTable.Paste(waveTable.CreateCopy(waveTable.Rows.Skip(copiedIndex).Take(copiedCount)), [waveTable.Rows[pastedIndex]]);
    }

    /// <summary>Pastes rows that do not say which table they are from, as rows from a spreadsheet do not.</summary>
    private static void PasteFromSpreadsheet(WaveTableFolderViewModel waveTableFolderViewModel, int round)
    {
        var copiedWaveRows = waveTableFolderViewModel.WaveTables[ExtendedIndex].CreateCopy(waveTableFolderViewModel.WaveTables[ExtendedIndex].Rows.Skip(14 + round).Take(2));
        var waveTable = waveTableFolderViewModel.WaveTables[SimultaneousIndex];
        waveTable.Paste(copiedWaveRows with { FilePath = null }, [waveTable.Rows[35]]);
    }

    private static void Repeat(int count, Action action)
    {
        for (var i = 0; i < count; i++)
            action();
    }

    private void AssertIsOneChange(string before, string after)
    {
        Assert.NotEqual(before, after);

        _waveTableFolderViewModel.Undo();
        Assert.Equal(before, GetScreen());
        Assert.False(_waveTableFolderViewModel.CanUndo);

        _waveTableFolderViewModel.Redo();
        Assert.Equal(after, GetScreen());
        Assert.False(_waveTableFolderViewModel.CanRedo);
    }

    private WaveCellViewModel GetCell(int tableIndex, string parameterName, int rowIndex = 0)
    {
        return _waveTableFolderViewModel.WaveTables[tableIndex].Rows[rowIndex][parameterName];
    }

    private ClassicWaves LoadClassic()
    {
        return WaveTableFile.Load<ClassicWaves>(Path.Combine(_folderPath, WaveTableFileNames.Classic));
    }

    /// <summary>Gets everything in every table, as it is on the screen.</summary>
    private string GetScreen()
    {
        return string.Join('\n', _waveTableFolderViewModel.WaveTables.SelectMany(waveTable =>
            waveTable.Rows.Select(row => string.Join(' ', row.GetTexts())).Append(waveTable.RepeatedCount.Text)));
    }
}
