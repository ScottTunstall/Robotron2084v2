using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>A wave table's file on the screen: its waves, how many of them repeat, and what is wrong with them.</summary>
/// <remarks>It cannot be saved while anything is wrong. The rules are the game's own.</remarks>
public abstract class WaveTableViewModel
{
    private readonly WaveSpreadsheetText _waveSpreadsheetText;

    /// <summary>Whether several changes are being made that count as one.</summary>
    private bool _isChangingTogether;

    /// <summary>Makes the table.</summary>
    /// <param name="title">Which games play the waves.</param>
    /// <param name="filePath">The file.</param>
    /// <param name="waveRowType">What kind of waves they are.</param>
    /// <param name="rows">The waves, wave 1 first.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat for ever after its last one.</param>
    protected WaveTableViewModel(string title, string filePath, WaveRowType waveRowType, ImmutableArray<WaveRowViewModel> rows, int repeatedCount)
    {
        Title = title;
        FilePath = filePath;
        Parameters = waveRowType.Parameters;
        Rows = rows;
        _waveSpreadsheetText = new WaveSpreadsheetText(Parameters);
        RepeatedCount = new WaveCellViewModel(nameof(RepeatedCount), typeof(int), repeatedCount.ToString(), WaveLimit.CreateForRepeatedCount(rows.Length));

        foreach (var cell in Rows.SelectMany(row => row.Cells).Append(RepeatedCount))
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

    /// <summary>What each wave says: the grid's columns.</summary>
    public ImmutableArray<WaveParameter> Parameters { get; }

    /// <summary>The waves, wave 1 first.</summary>
    public ImmutableArray<WaveRowViewModel> Rows { get; }

    /// <summary>How many waves at the end of the table repeat for ever after its last one.</summary>
    public WaveCellViewModel RepeatedCount { get; }

    /// <summary>What is wrong with the table, a sentence for each problem. It can only be saved when there are none.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Whether something has been changed since the table was loaded or saved.</summary>
    public bool HasUnsavedChanges { get; private set; }

    /// <summary>Copies waves, as they are on the screen.</summary>
    /// <param name="waveRowViewModels">The waves, in the order to copy them.</param>
    public CopiedWaveRows CreateCopy(IEnumerable<WaveRowViewModel> waveRowViewModels)
    {
        return new CopiedWaveRows(_waveSpreadsheetText.Write(waveRowViewModels), FilePath);
    }

    /// <summary>Gets what stops copied waves being pasted.</summary>
    /// <param name="copiedWaveRows">The copied waves, or null when there are none.</param>
    /// <param name="selectedRows">The waves that are selected, in the order of the table.</param>
    /// <returns>A sentence, or null when they can be pasted.</returns>
    public string? GetPasteProblem(CopiedWaveRows? copiedWaveRows, ImmutableArray<WaveRowViewModel> selectedRows)
    {
        if (selectedRows.IsDefaultOrEmpty)
            return "No waves are selected.";

        if (!selectedRows.All(Rows.Contains))
            return "The selected waves are not in this table.";

        if (copiedWaveRows is null)
            return "There are no copied rows.";

        if (IsFromAnotherTable(copiedWaveRows))
            return "The copied rows are from another table. Rows can only be pasted into the table they were copied from.";

        if (_waveSpreadsheetText.GetProblem(copiedWaveRows.Text) is { } textProblem)
            return textProblem;

        var copiedCount = _waveSpreadsheetText.Read(copiedWaveRows.Text).Length;
        if (GetRowsToChange(selectedRows, copiedCount).Length < copiedCount)
            return $"There is no room for the copied rows. There are {copiedCount}, and wave {selectedRows[0].WaveNumber} is too near the end of the table.";

        return null;
    }

    /// <summary>Changes waves to be the same as copied ones. They keep their own numbers.</summary>
    /// <param name="copiedWaveRows">The copied waves.</param>
    /// <param name="selectedRows">The waves that are selected, in the order of the table.</param>
    /// <returns>The waves that were pasted over (<see cref="GetRowsToChange" />).</returns>
    /// <exception cref="InvalidOperationException">They cannot be pasted (<see cref="GetPasteProblem" />). Nothing is changed.</exception>
    public ImmutableArray<WaveRowViewModel> Paste(CopiedWaveRows copiedWaveRows, ImmutableArray<WaveRowViewModel> selectedRows)
    {
        if (GetPasteProblem(copiedWaveRows, selectedRows) is { } problem)
            throw new InvalidOperationException(problem);

        var copiedWaves = _waveSpreadsheetText.Read(copiedWaveRows.Text);
        var rowsToChange = GetRowsToChange(selectedRows, copiedWaves.Length);
        ChangeTogether(() => PasteOver(rowsToChange, copiedWaves));
        return rowsToChange;
    }

    /// <summary>Makes the dialog that changes one of the waves. Each game has one of its own.</summary>
    /// <param name="waveRowViewModel">The wave.</param>
    public abstract IWaveDialog CreateDialog(WaveRowViewModel waveRowViewModel);

    /// <summary>Makes the table as the game reads it, to be saved. <see cref="MarkAsSaved" /> has to be called once it has been.</summary>
    /// <remarks>The game's own checks are made again here, so a table the game would refuse can never reach the file.</remarks>
    /// <exception cref="InvalidOperationException">Something is wrong with the table (<see cref="Problems" />).</exception>
    public WavesToSave CreateWavesToSave()
    {
        if (Problems.Count > 0)
            throw new InvalidOperationException("The wave table has something wrong with it, so it cannot be saved.");

        return new WavesToSave(FilePath, CreateWaves());
    }

    /// <summary>Notes that the table is in its file as it is on the screen.</summary>
    public void MarkAsSaved()
    {
        HasUnsavedChanges = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Makes the game's own table from the rows. Nothing is wrong with them when this is called.</summary>
    protected abstract object CreateWaves();

    /// <summary>Notes that something was changed, and looks for problems again.</summary>
    private void RecordChange()
    {
        HasUnsavedChanges = true;
        if (!_isChangingTogether)
            FindProblems();
    }

    private void FindProblems()
    {
        Problems = GetProblems();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Makes several changes, and looks for problems only once, after the last. Looking after each one is slow.</summary>
    /// <remarks>It looks even if the changes stop part way, so that the problems always fit what is on the screen.</remarks>
    /// <param name="change">Makes the changes.</param>
    private void ChangeTogether(Action change)
    {
        _isChangingTogether = true;
        try
        {
            change();
        }
        finally
        {
            _isChangingTogether = false;
            FindProblems();
        }
    }

    private bool IsFromAnotherTable(CopiedWaveRows copiedWaveRows)
    {
        return copiedWaveRows.FilePath is { } filePath && !string.Equals(filePath, FilePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Gets the waves that copied ones go over.</summary>
    /// <param name="selectedRows">The waves that are selected, in the order of the table.</param>
    /// <param name="copiedCount">How many waves were copied.</param>
    /// <returns>
    ///     All the selected waves, when the copied ones fill them exactly, once or several times over. Otherwise as many as were
    ///     copied, from the first selected one down, or fewer when the table ends before that.
    /// </returns>
    private ImmutableArray<WaveRowViewModel> GetRowsToChange(ImmutableArray<WaveRowViewModel> selectedRows, int copiedCount)
    {
        if (selectedRows.Length % copiedCount == 0)
            return selectedRows;

        return [.. Rows.Skip(Rows.IndexOf(selectedRows[0])).Take(copiedCount)];
    }

    /// <summary>Puts copied waves over others, starting again from the first when there are more to change than were copied.</summary>
    private static void PasteOver(ImmutableArray<WaveRowViewModel> rowsToChange, ImmutableArray<ImmutableArray<string>> copiedWaves)
    {
        for (var i = 0; i < rowsToChange.Length; i++)
            rowsToChange[i].Paste(copiedWaves[i % copiedWaves.Length]);
    }

    private IReadOnlyList<string> GetProblems()
    {
        List<string> problems = [];
        if (RepeatedCount.GetProblem() is { } repeatedCountProblem)
            problems.Add(repeatedCountProblem);

        problems.AddRange(Rows.SelectMany(row => row.GetProblems().Select(problem => $"Wave {row.WaveNumber}: {problem}")));
        return problems;
    }
}
