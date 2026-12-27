using System.IO;
using System.Security.Cryptography;
using Robotron2084.Persistence;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>Loads and saves the game's own wave table files.</summary>
/// <remarks>
///     It remembers a fingerprint of what was in each file, made from every byte, so a file that was only opened and saved again
///     with the same contents does not count as changed.
/// </remarks>
public sealed class WaveTableRepository : IWaveTableRepository
{
    /// <summary>The fingerprint of a file that is not there.</summary>
    private const string MissingFileFingerprint = "";

    /// <summary>The fingerprint of what was in each file when it was last loaded or saved here, by its path.</summary>
    private readonly Dictionary<string, string> _fingerprintsByPath = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    /// <remarks>The fingerprint is taken first, so a change made while the file is being read is noticed when it is saved.</remarks>
    public TWaves Load<TWaves>(string filePath) where TWaves : class
    {
        _fingerprintsByPath[filePath] = GetFileFingerprint(filePath);
        return WaveTableFile.Load<TWaves>(filePath);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetPathsChangedOutside(IEnumerable<string> filePaths)
    {
        return [.. filePaths.Where(filePath => GetFileFingerprint(filePath) != _fingerprintsByPath[filePath])];
    }

    /// <inheritdoc />
    public void AcceptOutsideChanges(IEnumerable<string> filePaths)
    {
        foreach (var filePath in filePaths)
            _fingerprintsByPath[filePath] = GetFileFingerprint(filePath);
    }

    /// <inheritdoc />
    public void Save(IReadOnlyList<WavesToSave> wavesToSave)
    {
        var fileContents = wavesToSave.Select(waves => WaveTableFile.CreateFileContent(waves.FilePath, waves.Waves)).ToArray();
        var changedPaths = GetPathsChangedOutside(fileContents.Select(fileContent => fileContent.Path));
        if (changedPaths.Count > 0)
            throw new PersistenceException($"Nothing was saved, because another program has changed {string.Join(" and ", changedPaths)}.");

        AtomicFileSet.WriteAll(fileContents);
        foreach (var fileContent in fileContents)
            _fingerprintsByPath[fileContent.Path] = CreateFingerprint(fileContent.Bytes.AsSpan());
    }

    private static string GetFileFingerprint(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return MissingFileFingerprint;

            return CreateFingerprint(File.ReadAllBytes(filePath));
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The wave table file {filePath} could not be read: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The wave table file {filePath} could not be opened: {exception.Message}", exception);
        }
    }

    private static string CreateFingerprint(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
