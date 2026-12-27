using System.Collections.Immutable;
using System.IO;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>The wave tables in the game's <c>Content/Waves</c> folder, loaded and saved together. Each has a tab of its own.</summary>
public sealed class WaveTableFolderViewModel
{
    private readonly IWaveTableRepository _waveTableRepository;

    private WaveTableFolderViewModel(string folderPath, ImmutableArray<WaveTableViewModel> waveTables, IWaveTableRepository waveTableRepository)
    {
        FolderPath = folderPath;
        WaveTables = waveTables;
        _waveTableRepository = waveTableRepository;
    }

    /// <summary>The folder.</summary>
    public string FolderPath { get; }

    /// <summary>The tables, in the order of their tabs.</summary>
    public ImmutableArray<WaveTableViewModel> WaveTables { get; }

    /// <summary>Loads the tables.</summary>
    /// <param name="folderPath">The folder they are in.</param>
    /// <param name="waveTableDefinitions">Which tables to load, in the order of their tabs.</param>
    /// <param name="waveTableRepository">Where they are loaded from and saved to. It must be a new one, because it remembers what it loaded.</param>
    /// <exception cref="PersistenceException">One of the files cannot be read, or the game would not accept it.</exception>
    public static WaveTableFolderViewModel Load(string folderPath, IEnumerable<WaveTableDefinition> waveTableDefinitions, IWaveTableRepository waveTableRepository)
    {
        var fullFolderPath = Path.GetFullPath(folderPath);
        var waveTables = waveTableDefinitions.Select(waveTableDefinition => waveTableDefinition.Load(waveTableRepository, fullFolderPath));
        return new WaveTableFolderViewModel(fullFolderPath, [.. waveTables], waveTableRepository);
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

        var tablesToSave = GetTablesToSave();
        _waveTableRepository.Save([.. tablesToSave.Select(waveTable => waveTable.CreateWavesToSave())]);
        foreach (var waveTable in tablesToSave)
            waveTable.MarkAsSaved();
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
