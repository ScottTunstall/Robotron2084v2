using Robotron2084.Session.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Reads what each wave contains from its wave table: how many of each robot, and how fast and how often they act.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads the wave
///             tables when a wave begins
///         </item>
///         <item>
///             Disassembly: <c>$2B7C</c>, which reads the counts at <c>$2E24</c> and the settings at
///             <c>$2C20</c>
///         </item>
///     </list>
///     <para>
///         Each game style and game mode has its own wave table (<see cref="WaveTables" />, notes §11, §157), where the
///         waves after the last repeat the ones at the end of the table. If a <c>CustomWaveTable.csv</c> file is found,
///         either at a path it is given or in the game's <c>Content</c> folder, its rows are used instead of the one-player
///         CLASSIC table and start again from the top after the last row. A missing or damaged file is ignored. Port only:
///         the arcade has no custom table, so a custom table silently replaces the CLASSIC waves.
///     </para>
/// </remarks>
public sealed class WaveTableReader
{
    /// <summary>The rows of the table that replaces the one-player CLASSIC wave table, or null to use that table.</summary>
    private readonly CustomWaveTableRow[]? _customWaveTable;

    /// <summary>Makes a reader that looks for a <c>CustomWaveTable.csv</c> in the game's <c>Content</c> folder.</summary>
    public WaveTableReader()
        : this(null)
    {
    }

    /// <summary>Makes a reader that looks for a table that replaces the one-player CLASSIC wave table.</summary>
    /// <param name="customWaveTablePath">
    ///     The path of a CSV file whose header reads Wave, GruntCount, HulkCount, SpheroidCount,
    ///     QuarkCount, ElectrodeCount, MaxEnforcersPerSpheroid, MaxTanksPerQuark. When it is null, the game's <c>Content</c>
    ///     folder is looked in.
    /// </param>
    public WaveTableReader(string? customWaveTablePath)
    {
        _customWaveTable = LoadTable(customWaveTablePath);
    }

    /// <summary>Reads what a wave contains from the wave table for its game style and game mode (<see cref="WaveTables" />).</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    /// <returns>The wave's parameters.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    /// <exception cref="Persistence.PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public WaveParams ReadWave(int waveNumber, GameStyle gameStyle, GameMode gameMode)
    {
        return GetTableRow(WaveTables.Get(gameStyle, gameMode), waveNumber);
    }

    /// <summary>Gets a wave from a table: its row, or the replacement table's row when the table is the one-player CLASSIC one.</summary>
    /// <param name="table">The table.</param>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    private WaveParams GetTableRow(WaveTable table, int waveNumber)
    {
        if (_customWaveTable is { Length: > 0 } customTable && ReferenceEquals(table, WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer)))
            return CreateFromCustomRow(customTable[(waveNumber - 1) % customTable.Length], waveNumber);

        return WaveParams.CreateFromWave(waveNumber, table.GetParameters(waveNumber));
    }

    /// <summary>Makes a wave from a row of the replacement table.</summary>
    /// <param name="customWaveTableRow">The row.</param>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    private static WaveParams CreateFromCustomRow(CustomWaveTableRow customWaveTableRow, int waveNumber)
    {
        return new WaveParams(
            waveNumber,
            customWaveTableRow.GruntCount,
            ElectrodeCount: customWaveTableRow.ElectrodeCount,
            HulkCount: customWaveTableRow.HulkCount,
            SpheroidCount: customWaveTableRow.SpheroidCount,
            QuarkCount: customWaveTableRow.QuarkCount,
            MaxEnforcersPerSpheroid: customWaveTableRow.MaxEnforcersPerSpheroid,
            MaxTanksPerQuark: customWaveTableRow.MaxTanksPerQuark,
            EnemySpeedBonus: Math.Min(waveNumber - 1, SpawnTuning.EnemySpeedBonusMaxPerWave));
    }

    /// <summary>Reads the replacement table.</summary>
    /// <param name="path">The CSV file's path, or null for the one in the game's <c>Content</c> folder.</param>
    /// <returns>The rows, or null when there is no file, it is damaged or it has no rows.</returns>
    private static CustomWaveTableRow[]? LoadTable(string? path)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "Content", "CustomWaveTable.csv");
        if (!File.Exists(path))
            return null;

        try
        {
            List<CustomWaveTableRow> rows = [];
            foreach (var rawLine in File.ReadAllLines(path))
            {
                if (!TryParseRow(rawLine.Trim(),
                        out var customWaveTableRow))
                    return null; // malformed data row -> treat the whole table as unusable

                if (customWaveTableRow is not null)
                    rows.Add(customWaveTableRow);
            }

            if (rows.Count == 0)
                return null;

            return rows.ToArray();
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Reads one line of the replacement table.</summary>
    /// <param name="line">The trimmed line.</param>
    /// <param name="customWaveTableRow">The parsed row, or null for a line to skip (blank, the header, or no usable wave number).</param>
    /// <returns>False when the line is a data row with a malformed or impossible number: a count below 0, or a drop limit below 1.</returns>
    private static bool TryParseRow(string line, out CustomWaveTableRow? customWaveTableRow)
    {
        customWaveTableRow = null;
        var fields = line.Split(',');
        if (line.Length == 0 || fields.Length != 8 || !int.TryParse(fields[0], out var wave) || wave <= 0)
            return true;

        var counts = new int[fields.Length - 1];
        for (var i = 0; i < counts.Length; i++)
            if (!int.TryParse(fields[i + 1], out counts[i]))
                return false;

        if (!AreValidCounts(counts))
            return false;

        customWaveTableRow = new CustomWaveTableRow(counts[0], counts[1], counts[2], counts[3], counts[4], counts[5], counts[6]);
        return true;
    }

    /// <summary>
    ///     Says whether the numbers of a row of the replacement table make a wave that can be played: no count below 0, and
    ///     each drop limit at least 1 (a limit is what a random drop is picked up to).
    /// </summary>
    /// <param name="counts">The seven numbers of the row, in the order of <see cref="CustomWaveTableRow" />.</param>
    /// <returns>True when every number is allowed.</returns>
    private static bool AreValidCounts(int[] counts)
    {
        const int CountsBeforeTheDropLimits = 5;
        var areCountsValid = counts.Take(CountsBeforeTheDropLimits).All(count => count >= 0);
        var areDropLimitsValid = counts.Skip(CountsBeforeTheDropLimits).All(limit => limit >= 1);
        return areCountsValid && areDropLimitsValid;
    }
}
