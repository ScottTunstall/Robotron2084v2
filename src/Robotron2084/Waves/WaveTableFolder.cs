using Robotron2084.Persistence;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>The folder the wave tables' files are in. It can find the files that cannot be loaded, and put them back as they came with the game.</summary>
/// <remarks>A file is put back from the tables in the code, such as <see cref="ClassicWaveTableDefaults" />, which no file can change.</remarks>
/// <param name="path">The folder.</param>
public sealed class WaveTableFolder(string path)
{
    /// <summary>The folder the game's own tables are in.</summary>
    public static readonly WaveTableFolder Default = new(Path.Combine(AppContext.BaseDirectory, "Content", "Waves"));

    /// <summary>Gets the files that cannot be loaded, whatever the reason: missing, locked, damaged, or with waves that cannot be played.</summary>
    /// <returns>A fault for each of those files, or nothing when all of them can be loaded.</returns>
    public IReadOnlyList<WaveTableFault> GetFaults()
    {
        List<WaveTableFault> waveTableFaults = [];
        foreach (var fileName in WaveTableFileNames.All)
        {
            try
            {
                Check(fileName);
            }
            catch (PersistenceException exception)
            {
                waveTableFaults.Add(new WaveTableFault(fileName, exception.Message));
            }
        }

        return waveTableFaults;
    }

    /// <summary>Loads the CLASSIC wave table.</summary>
    /// <exception cref="PersistenceException">The file cannot be read, or has waves in it that cannot be played.</exception>
    public ClassicWaves LoadClassic()
    {
        return WaveTableFile.Load<ClassicWaves>(GetFilePath(WaveTableFileNames.Classic));
    }

    /// <summary>Loads an EXTENDED wave table.</summary>
    /// <param name="fileName">The file's name: <see cref="WaveTableFileNames.Extended" /> or <see cref="WaveTableFileNames.TwoPlayerSimultaneousExtended" />.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or has waves in it that cannot be played.</exception>
    public ExtendedWaves LoadExtended(string fileName)
    {
        return WaveTableFile.Load<ExtendedWaves>(GetFilePath(fileName));
    }

    /// <summary>Puts files back as they came with the game. Whatever was in them is lost. The other files are left as they are.</summary>
    /// <param name="waveTableFaults">The faults of the files to put back.</param>
    /// <exception cref="PersistenceException">A file could not be written.</exception>
    public void Revert(IEnumerable<WaveTableFault> waveTableFaults)
    {
        foreach (var waveTableFault in waveTableFaults)
            Revert(waveTableFault.FileName);
    }

    /// <summary>Loads a file only to find out whether it can be.</summary>
    /// <param name="fileName">The file's name, one of <see cref="WaveTableFileNames" />.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or has waves in it that cannot be played.</exception>
    private void Check(string fileName)
    {
        if (fileName == WaveTableFileNames.Classic)
            LoadClassic();
        else
            LoadExtended(fileName);
    }

    /// <summary>Puts a file back from the table in the code that it came with the game holding.</summary>
    /// <param name="fileName">The file's name.</param>
    /// <exception cref="ArgumentException">There is no table for a file with that name.</exception>
    /// <exception cref="PersistenceException">The file could not be written.</exception>
    private void Revert(string fileName)
    {
        var filePath = GetFilePath(fileName);
        switch (fileName)
        {
            case WaveTableFileNames.Classic:
                WaveTableFile.Save(filePath, ClassicWaveTableDefaults.Table);
                break;
            case WaveTableFileNames.Extended:
                WaveTableFile.Save(filePath, ExtendedWaveTableDefaults.Table);
                break;
            case WaveTableFileNames.TwoPlayerSimultaneousExtended:
                WaveTableFile.Save(filePath, TwoPlayerSimultaneousExtendedWaveTableDefaults.Table);
                break;
            default:
                throw new ArgumentException($"{fileName} is not a wave table's file.", nameof(fileName));
        }
    }

    /// <summary>Gets a file's whole path.</summary>
    /// <param name="fileName">The file's name.</param>
    private string GetFilePath(string fileName)
    {
        return Path.Combine(path, fileName);
    }
}
