using System.Collections.Immutable;
using Robotron2084.Persistence;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>A wave table's file on the screen: its waves, the numbers that are about the whole table, and what is wrong with them.</summary>
/// <remarks>It cannot be saved while anything is wrong. The rules are the game's own (<see cref="WaveTable.GetProblems" />).</remarks>
public sealed class WaveTableViewModel
{
    private WaveTableViewModel(string title, string filePath, WaveTableFormat waveTableFormat, WaveTable waveTable)
    {
        Title = title;
        FilePath = filePath;
        Format = waveTableFormat;
        Rows = [.. waveTable.Waves.Select(waveTableRow => new WaveRowViewModel(waveTableRow))];
        RepeatedCount = new WaveCellViewModel(nameof(WaveTable.RepeatedCount), typeof(int), waveTable.RepeatedCount.ToString(),
            WaveLimits.GetForRepeatedCount(Rows.Length));
        WholeFamilyRescuesForBonusWave = new WaveCellViewModel(nameof(WaveTable.WholeFamilyRescuesForBonusWave), typeof(int),
            waveTable.WholeFamilyRescuesForBonusWave?.ToString() ?? string.Empty, WaveLimits.WholeFamilyRescuesForBonusWave, true);

        foreach (var cell in Rows.SelectMany(row => row.Cells).Append(RepeatedCount).Append(WholeFamilyRescuesForBonusWave))
            cell.PropertyChanged += (_, _) => RecordChange();
    }

    /// <summary>Raised when something in the table is changed, and when it is saved.</summary>
    /// <remarks>
    ///     It is not <c>INotifyPropertyChanged</c>, which could make the grid read <see cref="Rows" /> again and build itself
    ///     anew while a cell is being edited.
    /// </remarks>
    public event EventHandler? Changed;

    /// <summary>Which games play the waves, for the table's tab.</summary>
    public string Title { get; }

    /// <summary>The file the table was loaded from, and is saved to.</summary>
    public string FilePath { get; }

    /// <summary>What the file has in it. Nothing else is shown.</summary>
    public WaveTableFormat Format { get; }

    /// <summary>The waves, wave 1 first.</summary>
    public ImmutableArray<WaveRowViewModel> Rows { get; }

    /// <summary>How many waves at the end of the table repeat for ever after its last one.</summary>
    public WaveCellViewModel RepeatedCount { get; }

    /// <summary>How many waves in a row the whole family must be rescued in to earn a bonus wave, or empty for no bonus waves.</summary>
    public WaveCellViewModel WholeFamilyRescuesForBonusWave { get; }

    /// <summary>What is wrong with the table, a sentence for each problem. It can only be saved when there are none.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Whether something has been changed since the table was loaded or saved.</summary>
    public bool HasUnsavedChanges { get; private set; }

    /// <summary>Loads a table.</summary>
    /// <param name="title">Which games play the waves.</param>
    /// <param name="filePath">The file.</param>
    /// <param name="waveTableFormat">What the file has in it.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public static WaveTableViewModel Load(string title, string filePath, WaveTableFormat waveTableFormat)
    {
        return new WaveTableViewModel(title, filePath, waveTableFormat, WaveTableFile.Load(filePath, waveTableFormat));
    }

    /// <summary>Saves the table to its file, as the game reads it.</summary>
    /// <exception cref="InvalidOperationException">Something is wrong with the table (<see cref="Problems" />). The file is left as it was.</exception>
    /// <exception cref="PersistenceException">The file could not be written.</exception>
    public void Save()
    {
        if (Problems.Count > 0)
            throw new InvalidOperationException("The wave table has something wrong with it, so it cannot be saved.");

        // The table checks everything again as it is made, so one the game would refuse can never reach the file.
        var waves = Rows.Select(row => row.GetWaveTableRow()!).ToImmutableArray();
        var waveTable = new WaveTable(waves, (int)RepeatedCount.GetValue()!, (int?)WholeFamilyRescuesForBonusWave.GetValue());
        WaveTableFile.Save(FilePath, waveTable, Format);

        HasUnsavedChanges = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Notes that something was changed, and looks for problems again.</summary>
    private void RecordChange()
    {
        HasUnsavedChanges = true;
        Problems = GetProblems();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private IReadOnlyList<string> GetProblems()
    {
        var tableProblems = new[] { RepeatedCount.GetProblem(), WholeFamilyRescuesForBonusWave.GetProblem() }.OfType<string>();
        var waveProblems = Rows.SelectMany(row => row.GetProblems().Select(problem => $"Wave {row.WaveNumber}: {problem}"));
        return [.. tableProblems, .. waveProblems];
    }
}
