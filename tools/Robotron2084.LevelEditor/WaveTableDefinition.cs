using System.IO;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>One of the wave tables that can be edited: which games play it, and how it is loaded.</summary>
/// <param name="title">Which games play the waves.</param>
/// <param name="fileName">The name of its file.</param>
/// <param name="load">Loads it from a repository, given its title and the path of its file.</param>
public sealed class WaveTableDefinition(string title, string fileName, Func<IWaveTableRepository, string, string, WaveTableViewModel> load)
{
    /// <summary>Loads the table.</summary>
    /// <param name="waveTableRepository">Where from.</param>
    /// <param name="folderPath">The folder its file is in.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public WaveTableViewModel Load(IWaveTableRepository waveTableRepository, string folderPath)
    {
        return load(waveTableRepository, title, Path.Combine(folderPath, fileName));
    }
}
