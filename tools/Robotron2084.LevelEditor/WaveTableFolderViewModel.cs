using System.Collections.Immutable;
using System.IO;
using Robotron2084.Persistence;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>The wave tables in the game's <c>Content/Waves</c> folder, loaded and saved together. Each has a tab of its own.</summary>
public sealed class WaveTableFolderViewModel
{
    /// <summary>The tables that can be played, in the order of their tabs, each with the games that play it.</summary>
    private static readonly ImmutableArray<(string FileName, string Title)> Files =
    [
        (WaveTableFileNames.Classic, "CLASSIC: one player / two player alternate"),
        (WaveTableFileNames.Extended, "EXTENDED: one player / two player alternate"),
        (WaveTableFileNames.TwoPlayerSimultaneousExtended, "EXTENDED: two player simultaneous")
    ];

    private WaveTableFolderViewModel(string folderPath)
    {
        FolderPath = folderPath;
        WaveTables = [.. Files.Select(file => WaveTableViewModel.Load(file.Title, Path.Combine(folderPath, file.FileName), WaveTableFormat.Get(file.FileName)))];
    }

    /// <summary>The folder.</summary>
    public string FolderPath { get; }

    /// <summary>The tables, in the order of their tabs.</summary>
    public ImmutableArray<WaveTableViewModel> WaveTables { get; }

    /// <summary>Loads the tables.</summary>
    /// <param name="folderPath">The folder they are in.</param>
    /// <exception cref="PersistenceException">One of the files cannot be read, or the game would not accept it.</exception>
    public static WaveTableFolderViewModel Load(string folderPath)
    {
        return new WaveTableFolderViewModel(folderPath);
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

    /// <summary>Saves the tables that have been changed. The other files are not touched.</summary>
    /// <exception cref="InvalidOperationException">Something is wrong with one of the tables (<see cref="GetProblems" />). No file is changed.</exception>
    /// <exception cref="PersistenceException">A file could not be written.</exception>
    public void Save()
    {
        if (GetProblems().Count > 0)
            throw new InvalidOperationException("A wave table has something wrong with it, so nothing can be saved.");

        foreach (var waveTable in WaveTables.Where(waveTable => waveTable.HasUnsavedChanges))
            waveTable.Save();
    }
}
