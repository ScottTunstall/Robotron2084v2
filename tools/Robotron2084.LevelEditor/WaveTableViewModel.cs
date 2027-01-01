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

    /// <summary>What is in the table's file.</summary>
    private WaveTableContent _savedContent;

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
        RepeatedCount = CreateRepeatedCountCell(repeatedCount, rows.Length);

        Content = WaveTableContent.Create(Rows, RepeatedCount.Text);
        _savedContent = Content;

        RepeatedCount.PropertyChanged += (_, _) => RecordChange();
        foreach (var row in Rows)
            row.Changed += (_, _) => RecordChange();
    }

    /// <summary>Raised when something in the table is changed, and when it is saved.</summary>
    /// <remarks>
    ///     It is not <c>INotifyPropertyChanged</c>, which could make the grid read <see cref="Rows" /> again and build itself
    ///     anew while a cell is being edited.
    /// </remarks>
    public event EventHandler? Changed;

    /// <summary>Raised when somebody stops typing the number of waves to repeat.</summary>
    public event EventHandler? TypingFinished;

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

    /// <summary>What is in the table now.</summary>
    public WaveTableContent Content { get; private set; }

    /// <summary>Whether what is in the table is different from what is in its file.</summary>
    public bool HasUnsavedChanges => !Content.IsSameAs(_savedContent);

    /// <summary>Says what the game plays after the table's last wave, with an example. It says nothing while the number of waves to repeat is wrong.</summary>
    public string GetRepeatNote()
    {
        if (RepeatedCount.GetProblem() is not null)
            return "";

        var lastWave = Rows.Length;
        var firstRepeatedWave = lastWave - (int)RepeatedCount.GetValue()! + 1;
        if (firstRepeatedWave == lastWave)
            return $"Every wave after wave {lastWave} plays wave {lastWave} again.";

        return $"Wave {lastWave + 1} plays wave {firstRepeatedWave} again, wave {lastWave + 2} plays wave {firstRepeatedWave + 1}, and so on.";
    }

    /// <summary>Copies waves, as they are on the screen.</summary>
    /// <param name="waveRowViewModels">The waves, in the order to copy them.</param>
    public CopiedWaveRows CreateCopy(IEnumerable<WaveRowViewModel> waveRowViewModels)
    {
        return new CopiedWaveRows(_waveSpreadsheetText.Write(waveRowViewModels), FilePath);
    }

    /// <summary>Copies one value, as it is on the screen.</summary>
    /// <param name="cell">The value.</param>
    public CopiedWaveValue CreateCopy(WaveCellViewModel cell)
    {
        return new CopiedWaveValue(cell.Text, FilePath);
    }

    /// <summary>Changes waves to be the same as copied ones. They keep their own numbers.</summary>
    /// <param name="copiedWaveRows">The copied waves.</param>
    /// <param name="selectedRows">The waves that are selected, in the order of the table.</param>
    /// <returns>The waves that were pasted over (<see cref="GetRowsToChange" />).</returns>
    /// <exception cref="InvalidOperationException">They cannot be pasted (<see cref="GetPasteProblem(CopiedWaveRows, ImmutableArray{WaveRowViewModel})" />). Nothing is changed.</exception>
    public ImmutableArray<WaveRowViewModel> Paste(CopiedWaveRows copiedWaveRows, ImmutableArray<WaveRowViewModel> selectedRows)
    {
        if (GetPasteProblem(copiedWaveRows, selectedRows) is { } problem)
            throw new InvalidOperationException(problem);

        var copiedWaves = _waveSpreadsheetText.Read(copiedWaveRows.Text);
        var rowsToChange = GetRowsToChange(selectedRows, copiedWaves.Length);
        ChangeTogether(() => PasteOver(rowsToChange, copiedWaves));
        return rowsToChange;
    }

    /// <summary>Changes values to a copied one, as one change.</summary>
    /// <param name="copiedWaveValue">The copied value.</param>
    /// <param name="cells">The values that are selected.</param>
    /// <exception cref="InvalidOperationException">It cannot be pasted (<see cref="GetPasteProblem(CopiedWaveValue, ImmutableArray{WaveCellViewModel})" />). Nothing is changed.</exception>
    public void Paste(CopiedWaveValue copiedWaveValue, ImmutableArray<WaveCellViewModel> cells)
    {
        if (GetPasteProblem(copiedWaveValue, cells) is { } problem)
            throw new InvalidOperationException(problem);

        ChangeTogether(() =>
        {
            foreach (var cell in cells)
                cell.Paste(copiedWaveValue.Text.Trim());
        });
    }

    /// <summary>Gets what stops copied waves being pasted.</summary>
    /// <param name="copiedWaveRows">The copied waves, or null when there are none.</param>
    /// <param name="selectedRows">The waves that are selected, in the order of the table.</param>
    /// <returns>A sentence, or null when they can be pasted.</returns>
    public string? GetPasteProblem(CopiedWaveRows? copiedWaveRows, ImmutableArray<WaveRowViewModel> selectedRows)
    {
        if (GetSelectionProblem(selectedRows) is { } selectionProblem)
            return selectionProblem;

        if (copiedWaveRows is null)
            return "There are no copied rows.";

        if (IsAnotherTable(copiedWaveRows.FilePath))
            return "The copied rows are from another table. Rows can only be pasted into the table they were copied from.";

        if (_waveSpreadsheetText.GetProblem(copiedWaveRows.Text) is { } textProblem)
            return textProblem;

        var copiedCount = _waveSpreadsheetText.Read(copiedWaveRows.Text).Length;
        if (GetRowsToChange(selectedRows, copiedCount).Length < copiedCount)
            return $"There is no room for the copied rows. There are {copiedCount}, and wave {selectedRows[0].WaveNumber} is too near the end of the table.";

        return null;
    }

    /// <summary>Gets what stops a copied value being pasted.</summary>
    /// <param name="copiedWaveValue">The copied value, or null when there is none.</param>
    /// <param name="cells">The values that are selected. It goes over all of them, or none.</param>
    /// <returns>A sentence, or null when it can be pasted.</returns>
    public string? GetPasteProblem(CopiedWaveValue? copiedWaveValue, ImmutableArray<WaveCellViewModel> cells)
    {
        if (cells.IsDefaultOrEmpty)
            return "No value is selected.";

        var text = copiedWaveValue?.Text.Trim();
        if (string.IsNullOrEmpty(text))
            return "There is no copied value.";

        if (IsAnotherTable(copiedWaveValue!.FilePath))
            return "The copied value is from another table. It can only be pasted into the table it was copied from.";

        if (text.Any(char.IsControl))
            return "More than one value was copied. To paste rows, click the blank first column to select where they go.";

        return GetCellsProblem(text, cells);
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
        _savedContent = Content;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Notes that the table is taking the place of another with the same file, so what was saved from that one is what is in the file.</summary>
    /// <param name="waveTableViewModel">The other table.</param>
    public void TakeFileFrom(WaveTableViewModel waveTableViewModel)
    {
        _savedContent = waveTableViewModel._savedContent;
    }

    /// <summary>Puts back everything that was in the table at an earlier moment, as one change.</summary>
    /// <param name="waveTableContent">What was in it.</param>
    public void Restore(WaveTableContent waveTableContent)
    {
        ChangeTogether(() =>
        {
            foreach (var (row, texts) in Rows.Zip(waveTableContent.WaveTexts))
                row.SetTexts(texts);

            RepeatedCount.Text = waveTableContent.RepeatedCountText;
        });
    }

    /// <summary>Makes what is typed next into the number of waves to repeat a change of its own, to be undone by itself.</summary>
    public void FinishTyping()
    {
        TypingFinished?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Makes the game's own table from the rows. Nothing is wrong with them when this is called.</summary>
    protected abstract object CreateWaves();

    /// <summary>Notes that something was changed, if it was, and looks for problems again.</summary>
    private void RecordChange()
    {
        if (_isChangingTogether)
            return;

        var content = Content.CreateNext(Rows, RepeatedCount.Text);
        if (content.IsSameAs(Content))
            return;

        Content = content;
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
            RecordChange();
        }
    }

    private static WaveCellViewModel CreateRepeatedCountCell(int repeatedCount, int waveCount)
    {
        var text = new WaveParameterText("The number of waves to repeat",
            "The game does not end after the last wave. It goes back and plays the last few waves again, round and round. This is how many of them it repeats.");
        return new WaveCellViewModel(new WaveParameter(nameof(RepeatedCount), typeof(int), WaveLimit.CreateForRepeatedCount(waveCount), text), repeatedCount.ToString());
    }

    /// <summary>Gets what is wrong with the waves that are selected to be pasted over.</summary>
    /// <param name="selectedRows">The waves that are selected.</param>
    /// <returns>A sentence, or null when nothing is.</returns>
    private string? GetSelectionProblem(ImmutableArray<WaveRowViewModel> selectedRows)
    {
        if (selectedRows.IsDefaultOrEmpty)
            return "No waves are selected.";

        return selectedRows.All(Rows.Contains) ? null : "The selected waves are not in this table.";
    }

    /// <summary>Gets what stops a text being pasted into values of this table.</summary>
    /// <param name="text">The copied text, trimmed.</param>
    /// <param name="cells">The values that are selected.</param>
    /// <returns>A sentence, or null when it can be pasted.</returns>
    private static string? GetCellsProblem(string text, ImmutableArray<WaveCellViewModel> cells)
    {
        if (cells.Any(cell => cell.Name == nameof(WaveRowViewModel.WaveNumber)))
            return "A wave's number cannot be changed.";

        if (cells.FirstOrDefault(cell => !cell.IsEnabled) is { } greyCell)
            return $"{greyCell.Label} cannot be changed while it is grey.";

        return cells.Select(cell => cell.GetPasteProblem(text)).FirstOrDefault(problem => problem is not null);
    }

    /// <summary>Says whether something was copied from another table.</summary>
    /// <param name="copiedFilePath">The file of the table it was copied from, or null when it is from another program.</param>
    private bool IsAnotherTable(string? copiedFilePath)
    {
        return copiedFilePath is { } filePath && !string.Equals(filePath, FilePath, StringComparison.OrdinalIgnoreCase);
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
