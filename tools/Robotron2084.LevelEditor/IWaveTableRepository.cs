using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>Where wave tables are loaded from and saved to. It notices when another program changes one that it loaded.</summary>
public interface IWaveTableRepository
{
    /// <summary>Loads a table.</summary>
    /// <typeparam name="TWaves">Which game's waves they are.</typeparam>
    /// <param name="filePath">The table's file.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    TWaves Load<TWaves>(string filePath) where TWaves : class;

    /// <summary>Gets the files that something else has changed or deleted since they were loaded or saved here.</summary>
    /// <param name="filePaths">The files to look at. Each has been loaded.</param>
    /// <exception cref="PersistenceException">A file cannot be read.</exception>
    IReadOnlyList<string> GetPathsChangedOutside(IEnumerable<string> filePaths);

    /// <summary>Lets files be saved over although something else has changed them. What is in them now will be lost.</summary>
    /// <param name="filePaths">The files.</param>
    /// <exception cref="PersistenceException">A file cannot be read.</exception>
    void AcceptOutsideChanges(IEnumerable<string> filePaths);

    /// <summary>Saves tables. Either all of them are saved or none are.</summary>
    /// <param name="wavesToSave">The tables.</param>
    /// <exception cref="PersistenceException">
    ///     A file could not be written, or something else has changed one (<see cref="GetPathsChangedOutside" />).
    /// </exception>
    void Save(IReadOnlyList<WavesToSave> wavesToSave);
}
