using System.Text;
using System.Text.Json;
using Robotron2084.Persistence.Models;

namespace Robotron2084.Persistence;

/// <summary>
///     Persists the arcade's high score table (notes §98): the ALL-TIME list
///     (ROM <c>CMSCOR</c>) and the operator's top "GOD" entry — the two things the
///     arcade keeps in its battery-backed CMOS. TODAY'S list is NOT saved: the ROM
///     reloads it from its own factory table at every power-up (<c>CKHS</c>
///     <c>LDX #TODTAB / LDY #TODAYS / CMSMVV</c>), so the port does too
///     (<see cref="HighScoreTable.CreateFromSaved" />).
///     A missing file yields the ROM's factory defaults, the same way a fresh cabinet
///     comes up with RRTESTC's default table, under the factory top entry the store was given. A file that EXISTS but cannot be read or
///     parsed throws a <see cref="PersistenceException" /> naming it (ERR-1): silently
///     falling back would let the next save overwrite the user's table.
/// </summary>
public sealed class HighScoreStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly TopScoreEntry _factoryTopScoreEntry;
    private readonly string _filePath;

    /// <summary>Makes a store that keeps one high score table in one file.</summary>
    /// <param name="filePath">The file the table is kept in.</param>
    /// <param name="factoryTopScoreEntry">
    ///     The top entry a new table starts with: when the file is missing, and when the table is reset.
    /// </param>
    /// <exception cref="ArgumentException"><paramref name="filePath" /> is null or empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="factoryTopScoreEntry" /> is null.</exception>
    public HighScoreStore(string filePath, TopScoreEntry factoryTopScoreEntry)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentNullException.ThrowIfNull(factoryTopScoreEntry);

        _filePath = filePath;
        _factoryTopScoreEntry = factoryTopScoreEntry;
    }

    /// <summary>The top entry a new table starts with (test hook).</summary>
    internal TopScoreEntry FactoryTopScoreEntry => _factoryTopScoreEntry;

    /// <summary>The file the table is kept in (test hook).</summary>
    internal string FilePath => _filePath;

    /// <summary>Loads from a given file — the seam the tests use.</summary>
    /// <param name="path">The file.</param>
    /// <param name="factoryTopScoreEntry">The top entry a missing file or a file with none starts with; null for the arcade's.</param>
    public static HighScoreTable Load(string path, TopScoreEntry? factoryTopScoreEntry = null)
    {
        var usableFactoryTopScoreEntry = factoryTopScoreEntry ?? HighScoreTable.FactoryTopScoreEntry;
        if (!File.Exists(path))
            return HighScoreTable.CreateWithFactoryScores(usableFactoryTopScoreEntry);

        try
        {
            var savedTable = JsonSerializer.Deserialize<SavedTable>(File.ReadAllText(path))
                             ?? throw new JsonException("The file holds no table.");
            return HighScoreTable.CreateFromSaved(savedTable.TopScoreEntry, savedTable.AllTime, usableFactoryTopScoreEntry);
        }
        catch (FileNotFoundException)
        {
            return HighScoreTable.CreateWithFactoryScores(usableFactoryTopScoreEntry); // removed between the check and the read
        }
        catch (JsonException exception)
        {
            throw new PersistenceException($"The high score table file {path} is not valid JSON: {exception.Message}",
                exception);
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The high score table file {path} could not be read: {exception.Message}",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The high score table file {path} could not be opened: {exception.Message}",
                exception);
        }
    }

    /// <summary>Saves to a given file — the seam the tests use.</summary>
    public static void Save(string path, HighScoreTable highScoreTable)
    {
        var savedTable = new SavedTable(
            highScoreTable.TopScoreEntry,
            [.. highScoreTable.AllTime.Take(HighScoreTable.AllTimeCapacity)]);

        AtomicFile.WriteAllText(path, JsonSerializer.Serialize(savedTable, SerializerOptions),
            new UTF8Encoding(false));
    }

    /// <summary>The table: the saved all-time list + top entry, and the ROM's factory today's list.</summary>
    public HighScoreTable Load()
    {
        return Load(_filePath, _factoryTopScoreEntry);
    }

    /// <summary>Puts the table back on the factory scores, under this store's factory top entry, and saves it.</summary>
    public void ResetToFactoryScores()
    {
        Save(HighScoreTable.CreateWithFactoryScores(_factoryTopScoreEntry));
    }

    /// <summary>Saves the all-time list and the top entry (the two CMOS things).</summary>
    public void Save(HighScoreTable highScoreTable)
    {
        Save(_filePath, highScoreTable);
    }
}
