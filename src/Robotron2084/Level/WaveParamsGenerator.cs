using Robotron2084.Level.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Level;

/// <summary>Works out what each wave contains: how many of each robot, and how fast and how often they act.</summary>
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
///         By default it uses the arcade's own wave tables (
///         <see
///             cref="WaveTable" />
///         , notes §11), where the waves after the fortieth repeat the second half of the
///         table. If a <c>CustomWaveTable.csv</c> file is found, either at a path it is given or in the game's
///         <c>Content</c> folder, its rows are used instead and start again from the top after the last row.
///         A missing or damaged file is ignored. Port only: the arcade has no custom table, so a custom table
///         silently replaces the CLASSIC waves.
///     </para>
/// </remarks>
public sealed class WaveParamsGenerator
{
    /// <summary>The rows of the table that replaces the arcade's wave tables, or null to use the arcade's.</summary>
    private readonly CustomWaveTableRow[]? _customWaveTable;

    /// <summary>Makes a generator that looks for a <c>CustomWaveTable.csv</c> in the game's <c>Content</c> folder.</summary>
    public WaveParamsGenerator()
        : this(null)
    {
    }

    /// <summary>Makes a generator that looks for a table that replaces the arcade's wave tables.</summary>
    /// <param name="customWaveTablePath">
    ///     The path of a CSV file whose header reads Wave, GruntCount, HulkCount, SpheroidCount,
    ///     QuarkCount, ElectrodeCount, MaxEnforcersPerSpheroid, MaxTanksPerQuark. When it is null, the game's <c>Content</c>
    ///     folder is looked in.
    /// </param>
    public WaveParamsGenerator(string? customWaveTablePath)
    {
        _customWaveTable = LoadTable(customWaveTablePath);
    }

    /// <summary>Works out what a wave contains, in a game style.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <param name="gameStyle">
    ///     The game style. A <see cref="GameStyle.Classic" /> wave is the arcade's wave, with every
    ///     <see cref="GameStyle.Extended" /> setting off. An <see cref="GameStyle.Extended" /> wave is the same wave with the
    ///     author's own settings worked out on top (see <see cref="CreateExtended" />).
    /// </param>
    /// <returns>The wave's parameters.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    public WaveParams Generate(int waveNumber, GameStyle gameStyle)
    {
        var classicWaveParams = GenerateClassic(waveNumber);
        return gameStyle switch
        {
            GameStyle.Classic => classicWaveParams,
            GameStyle.Extended => CreateExtended(classicWaveParams),
            _ => throw new ArgumentOutOfRangeException(nameof(gameStyle), gameStyle, "Not a game style.")
        };
    }

    /// <summary>Makes the <see cref="GameStyle.Extended" /> wave from the arcade's wave.</summary>
    /// <param name="classicWaveParams">The arcade's wave, which is left as it is.</param>
    /// <returns>
    ///     The same wave, with the Berzerk robot's speech on when the wave has grunts and neither brains nor quarks (a
    ///     brain wave or a tank wave), and Gorf's speech off.
    /// </returns>
    private static WaveParams CreateExtended(WaveParams classicWaveParams)
    {
        var isBerzerkSpeakWave = classicWaveParams is { GruntCount: > 0, BrainCount: 0, QuarkCount: 0 };
        return classicWaveParams with { EnableBerzerkSpeak = isBerzerkSpeakWave, EnableGorfSpeak = false };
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

    /// <summary>Works out what a wave contains in the arcade's game.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <returns>The arcade's wave, or the replacement table's row for it.</returns>
    private WaveParams GenerateClassic(int waveNumber)
    {
        if (_customWaveTable is { Length: > 0 } table)
        {
            var customWaveTableRow = table[(waveNumber - 1) % table.Length];
            return new WaveParams(
                waveNumber,
                customWaveTableRow.GruntCount,
                HulkCount: customWaveTableRow.HulkCount,
                SpheroidCount: customWaveTableRow.SpheroidCount,
                QuarkCount: customWaveTableRow.QuarkCount,
                ElectrodeCount: customWaveTableRow.ElectrodeCount,
                MaxEnforcersPerSpheroid: customWaveTableRow.MaxEnforcersPerSpheroid,
                MaxTanksPerQuark: customWaveTableRow.MaxTanksPerQuark,
                EnemySpeedBonus: Math.Min(waveNumber - 1, SpawnTuning.EnemySpeedBonusMaxPerWave));
        }

        return WaveParams.CreateFromWave(waveNumber, WaveTable.GetParameters(waveNumber));
    }
}
