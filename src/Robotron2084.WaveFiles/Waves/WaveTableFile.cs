using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;

namespace Robotron2084.Waves;

/// <summary>Reads a wave table from its JSON file, and writes one. Port only: the arcade's table is in its ROM.</summary>
/// <remarks>
///     The file is a <see cref="ClassicWaves" /> or an <see cref="ExtendedWaves" />, with the names of its properties and of its
///     waves'. It is read strictly: a name that is unknown, missing or there twice is an error, so that a spelling mistake is never
///     ignored, and neither is something that only the other game has. Only the properties with a default value may be left out.
/// </remarks>
public static class WaveTableFile
{
    /// <summary>How the file's text is turned into bytes: UTF-8, with no mark at the start.</summary>
    private static readonly UTF8Encoding FileEncoding = new(false);

    /// <summary>How the file is read and written: strictly, a line for each value, with the electrode types by name.</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerOptions.Strict)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        WriteIndented = true
    };

    /// <summary>Loads a wave table.</summary>
    /// <typeparam name="TWaves">Which game's waves they are: <see cref="ClassicWaves" /> or <see cref="ExtendedWaves" />.</typeparam>
    /// <param name="path">The file.</param>
    /// <exception cref="PersistenceException">
    ///     The file is missing or cannot be read, or what is in it is not a wave table that can be played. The message names the file and says what is wrong.
    /// </exception>
    public static TWaves Load<TWaves>(string path) where TWaves : class
    {
        try
        {
            return JsonSerializer.Deserialize<TWaves>(File.ReadAllText(path), SerializerOptions)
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
    /// <typeparam name="TWaves">Which game's waves they are: <see cref="ClassicWaves" /> or <see cref="ExtendedWaves" />.</typeparam>
    /// <param name="path">The file. Its folder is made when it is not there.</param>
    /// <param name="waves">The table.</param>
    /// <exception cref="PersistenceException">The file could not be written.</exception>
    public static void Save<TWaves>(string path, TWaves waves) where TWaves : class
    {
        AtomicFile.WriteAllText(path, CreateText(waves), FileEncoding);
    }

    /// <summary>Makes what a wave table's file holds, without writing it, so that several can be saved together (<see cref="AtomicFileSet" />).</summary>
    /// <param name="path">The file.</param>
    /// <param name="waves">The table: a <see cref="ClassicWaves" /> or an <see cref="ExtendedWaves" />.</param>
    public static FileContent CreateFileContent(string path, object waves)
    {
        return new FileContent(path, [.. FileEncoding.GetBytes(CreateText(waves))]);
    }

    private static string CreateText(object waves)
    {
        return JsonSerializer.Serialize(waves, waves.GetType(), SerializerOptions) + Environment.NewLine;
    }
}
