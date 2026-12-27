using System.Text;
using System.Text.Json;
using Robotron2084.Persistence;

namespace Robotron2084.Waves;

/// <summary>Reads a wave table from its JSON file, and writes one. Port only: the arcade's table is in its ROM.</summary>
/// <remarks>
///     The file is one <see cref="WaveTable" />, with the names of its properties and of <see cref="Models.WaveTableRow" />'s. It is read
///     strictly: a name that is unknown, missing or there twice is an error, so that a spelling mistake is never ignored. Only the
///     properties with a default value may be left out, and a table's <see cref="WaveTableFormat" /> says which of them its file never has.
/// </remarks>
public static class WaveTableFile
{
    /// <summary>Loads a wave table.</summary>
    /// <param name="path">The file.</param>
    /// <param name="waveTableFormat">What the file has in it.</param>
    /// <exception cref="PersistenceException">
    ///     The file is missing or cannot be read, or what is in it is not a wave table that can be played. The message names the file and says what is wrong.
    /// </exception>
    public static WaveTable Load(string path, WaveTableFormat waveTableFormat)
    {
        try
        {
            return JsonSerializer.Deserialize<WaveTable>(File.ReadAllText(path), waveTableFormat.SerializerOptions)
                   ?? throw new JsonException("The file holds no table.");
        }
        catch (JsonException exception)
        {
            // The exception counts its lines from 0. It has no line when the whole file is at fault.
            var lineNumber = exception.LineNumber + 1 ?? 1;
            throw new PersistenceException($"The wave table file {path} is not a valid wave table. Line {lineNumber}: {exception.Message}", exception);
        }
        catch (ArgumentException exception)
        {
            throw new PersistenceException($"The wave table file {path} has waves that cannot be played:{Environment.NewLine}{exception.Message}", exception);
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The wave table file {path} could not be read: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The wave table file {path} could not be opened: {exception.Message}", exception);
        }
    }

    /// <summary>Saves a wave table, in place of what is in the file.</summary>
    /// <param name="path">The file. Its folder is made when it is not there.</param>
    /// <param name="waveTable">The table.</param>
    /// <param name="waveTableFormat">What the file has in it.</param>
    /// <exception cref="PersistenceException">The file could not be written.</exception>
    public static void Save(string path, WaveTable waveTable, WaveTableFormat waveTableFormat)
    {
        var text = JsonSerializer.Serialize(waveTable, waveTableFormat.SerializerOptions) + Environment.NewLine;
        AtomicFile.WriteAllText(path, text, new UTF8Encoding(false));
    }
}
