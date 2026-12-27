using System.IO;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>One of the wave tables that can be edited: what it is called, the waves it comes with, and how it is loaded.</summary>
/// <param name="waveTableNames">What it is called.</param>
/// <param name="defaultWaves">The waves it comes with, which are in the code so that no file can change them.</param>
/// <param name="load">Loads it from a repository, given its title and the path of its file.</param>
public sealed class WaveTableDefinition(WaveTableNames waveTableNames, object defaultWaves, Func<IWaveTableRepository, string, string, WaveTableViewModel> load)
{
    /// <summary>What it is called.</summary>
    public WaveTableNames Names => waveTableNames;

    /// <summary>Loads the table.</summary>
    /// <param name="waveTableRepository">Where from.</param>
    /// <param name="folderPath">The folder its file is in.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public WaveTableViewModel Load(IWaveTableRepository waveTableRepository, string folderPath)
    {
        return load(waveTableRepository, waveTableNames.Title, GetFilePath(folderPath));
    }

    /// <summary>Makes the table as it comes with the game, ready to be saved.</summary>
    /// <param name="folderPath">The folder its file is in.</param>
    public WavesToSave CreateDefaultWavesToSave(string folderPath)
    {
        return new WavesToSave(GetFilePath(folderPath), defaultWaves);
    }

    private string GetFilePath(string folderPath)
    {
        return Path.Combine(folderPath, waveTableNames.FileName);
    }
}
