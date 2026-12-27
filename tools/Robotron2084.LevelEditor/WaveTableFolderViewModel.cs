using System.Collections.Immutable;
using System.IO;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>The wave tables in the game's <c>Content/Waves</c> folder, loaded and saved together. Each has a tab of its own.</summary>
public sealed class WaveTableFolderViewModel
{
    private readonly ChangeHistory _changeHistory;
    private readonly ImmutableArray<WaveTableDefinition> _waveTableDefinitions;
    private readonly IWaveTableRepository _waveTableRepository;

    /// <summary>Whether a change is being undone or redone, which is not a change to undo in its turn.</summary>
    private bool _isRestoring;

    private WaveTableFolderViewModel(string folderPath, ImmutableArray<WaveTableDefinition> waveTableDefinitions, IWaveTableRepository waveTableRepository)
    {
        FolderPath = folderPath;
        _waveTableDefinitions = waveTableDefinitions;
        _waveTableRepository = waveTableRepository;
        WaveTables = [.. waveTableDefinitions.Select(LoadTable)];
        _changeHistory = new ChangeHistory(GetState());
    }

    /// <summary>Raised when something in any of the tables is changed or saved, and when one is replaced.</summary>
    public event EventHandler? Changed;

    /// <summary>The folder.</summary>
    public string FolderPath { get; }

    /// <summary>The tables, in the order of their tabs. One that is put back to its default waves is replaced by a new one.</summary>
    public ImmutableArray<WaveTableViewModel> WaveTables { get; private set; }

    /// <summary>Whether there is a change to undo, in any of the tables.</summary>
    public bool CanUndo => _changeHistory.CanUndo;

    /// <summary>Whether there is a change to redo, in any of the tables.</summary>
    public bool CanRedo => _changeHistory.CanRedo;

    /// <summary>Loads the tables.</summary>
    /// <param name="folderPath">The folder they are in.</param>
    /// <param name="waveTableDefinitions">Which tables to load, in the order of their tabs.</param>
    /// <param name="waveTableRepository">Where they are loaded from and saved to. It must be a new one, because it remembers what it loaded.</param>
    /// <exception cref="PersistenceException">One of the files cannot be read, or the game would not accept it.</exception>
    public static WaveTableFolderViewModel Load(string folderPath, IEnumerable<WaveTableDefinition> waveTableDefinitions, IWaveTableRepository waveTableRepository)
    {
        return new WaveTableFolderViewModel(Path.GetFullPath(folderPath), [.. waveTableDefinitions], waveTableRepository);
    }

    /// <summary>Gets what is wrong with any of the tables. Nothing can be saved until there is nothing.</summary>
    /// <returns>A sentence for each problem, which starts with the title of its table.</returns>
    public IReadOnlyList<string> GetProblems()
    {
        return [.. WaveTables.SelectMany(waveTable => waveTable.Problems.Select(problem => $"{waveTable.Title}: {problem}"))];
    }

    /// <summary>Says whether any of the tables has changes that have not been saved.</summary>
    public bool HasUnsavedChanges()
    {
        return WaveTables.Any(waveTable => waveTable.HasUnsavedChanges);
    }

    /// <summary>Gets the files that saving would write over although another program has changed them since they were loaded.</summary>
    /// <exception cref="PersistenceException">A file cannot be read.</exception>
    public IReadOnlyList<string> GetPathsChangedOutside()
    {
        return _waveTableRepository.GetPathsChangedOutside(GetPathsToSave());
    }

    /// <summary>Lets <see cref="Save" /> write over files that another program has changed. What it put in them will be lost.</summary>
    /// <exception cref="PersistenceException">A file cannot be read.</exception>
    public void AcceptOutsideChanges()
    {
        _waveTableRepository.AcceptOutsideChanges(GetPathsToSave());
    }

    /// <summary>Saves the tables that have been changed: all of them, or none if one cannot be saved. The other files are not touched.</summary>
    /// <exception cref="InvalidOperationException">Something is wrong with one of the tables (<see cref="GetProblems" />). No file is changed.</exception>
    /// <exception cref="PersistenceException">
    ///     A file could not be written, or another program has changed one (<see cref="GetPathsChangedOutside" />). Every table still has its changes.
    /// </exception>
    public void Save()
    {
        if (GetProblems().Count > 0)
            throw new InvalidOperationException("A wave table has something wrong with it, so nothing can be saved.");

        _changeHistory.FinishTyping();
        var tablesToSave = GetTablesToSave();
        _waveTableRepository.Save([.. tablesToSave.Select(waveTable => waveTable.CreateWavesToSave())]);
        foreach (var waveTable in tablesToSave)
            waveTable.MarkAsSaved();
    }

    /// <summary>
    ///     Puts tables back to the waves they come with, and saves them: all of them, or none if one cannot be saved. It is one change,
    ///     which can be undone. The other tables keep their changes, saved or not.
    /// </summary>
    /// <param name="waveTableDefinitions">The tables. They are some of the ones that were loaded.</param>
    /// <exception cref="PersistenceException">A file could not be read or written.</exception>
    public void ResetToDefaults(ImmutableArray<WaveTableDefinition> waveTableDefinitions)
    {
        var wavesToSave = waveTableDefinitions.Select(waveTableDefinition => waveTableDefinition.CreateDefaultWavesToSave(FolderPath)).ToArray();
        _waveTableRepository.AcceptOutsideChanges(wavesToSave.Select(waves => waves.FilePath));
        _waveTableRepository.Save(wavesToSave);

        try
        {
            foreach (var waveTableDefinition in waveTableDefinitions)
                WaveTables = WaveTables.SetItem(_waveTableDefinitions.IndexOf(waveTableDefinition), LoadTable(waveTableDefinition));
        }
        finally
        {
            RecordChange();
        }
    }

    /// <summary>Undoes the last change, whichever table it was in and whether or not it has been saved. No file is touched.</summary>
    /// <returns>Where it was, or null when it was in more than one table.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to undo (<see cref="CanUndo" />).</exception>
    public ChangedPlace? Undo()
    {
        var before = _changeHistory.Current;
        return Restore(before, _changeHistory.Undo());
    }

    /// <summary>Makes the last change that was undone again. No file is touched.</summary>
    /// <returns>Where it was, or null when it was in more than one table.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to redo (<see cref="CanRedo" />).</exception>
    public ChangedPlace? Redo()
    {
        var before = _changeHistory.Current;
        return Restore(before, _changeHistory.Redo());
    }

    private ChangedPlace? Restore(ImmutableArray<WaveTableState> before, ImmutableArray<WaveTableState> after)
    {
        _isRestoring = true;
        try
        {
            foreach (var (waveTable, waveTableState) in WaveTables.Zip(after))
            {
                waveTableState.WaveTable.TakeFileFrom(waveTable);
                waveTableState.WaveTable.Restore(waveTableState.Content);
            }

            WaveTables = [.. after.Select(waveTableState => waveTableState.WaveTable)];
        }
        finally
        {
            _isRestoring = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return ChangedPlace.Find(before, after);
    }

    private void RecordChange()
    {
        if (_isRestoring)
            return;

        _changeHistory.Record(GetState());
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private ImmutableArray<WaveTableState> GetState()
    {
        return [.. WaveTables.Select(waveTable => new WaveTableState(waveTable, waveTable.Content))];
    }

    private WaveTableViewModel LoadTable(WaveTableDefinition waveTableDefinition)
    {
        var waveTableViewModel = waveTableDefinition.Load(_waveTableRepository, FolderPath);
        waveTableViewModel.Changed += (_, _) => RecordChange();
        waveTableViewModel.TypingFinished += (_, _) => _changeHistory.FinishTyping();
        return waveTableViewModel;
    }

    private ImmutableArray<WaveTableViewModel> GetTablesToSave()
    {
        return [.. WaveTables.Where(waveTable => waveTable.HasUnsavedChanges)];
    }

    private IEnumerable<string> GetPathsToSave()
    {
        return GetTablesToSave().Select(waveTable => waveTable.FilePath);
    }
}
