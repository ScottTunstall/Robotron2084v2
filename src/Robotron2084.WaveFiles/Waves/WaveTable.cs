using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>
///     A table of waves: for each of them, how many of each robot there are, and how fast and how often they
///     act. Each game style and game mode has its own (<c>WaveTables</c>), so each can be changed without the
///     others.
/// </summary>
/// <remarks>
///     The arcade's table has forty waves, and the last twenty of them repeat for ever (<see cref="ResolveWave" />). A table is
///     kept in a file (<see cref="WaveTableFile" />), whose names are the names of the properties here and in <see cref="WaveTableRow" />.
/// </remarks>
public sealed class WaveTable
{
    /// <summary>Makes a table from its waves.</summary>
    /// <param name="waves">The waves, wave 1 first.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat for ever after its last one.</param>
    /// <param name="wholeFamilyRescuesForBonusWave">
    ///     How many waves in a row a player must rescue the whole family in to earn a bonus wave, or null when the game has no bonus waves.
    /// </param>
    /// <exception cref="ArgumentException">
    ///     Something is wrong with the table (<see cref="GetProblems" />). The message lists all of it.
    /// </exception>
    public WaveTable(ImmutableArray<WaveTableRow> waves, int repeatedCount, int? wholeFamilyRescuesForBonusWave = null)
    {
        var problems = GetProblems(waves, repeatedCount, wholeFamilyRescuesForBonusWave);
        if (problems.Count > 0)
            throw new ArgumentException(string.Join(Environment.NewLine, problems));

        Waves = waves;
        RepeatedCount = repeatedCount;
        WholeFamilyRescuesForBonusWave = wholeFamilyRescuesForBonusWave;
    }

    /// <summary>How many waves at the end of the table repeat for ever after its last one. The arcade's number is 20.</summary>
    public int RepeatedCount { get; }

    /// <summary>
    ///     How many waves in a row a player must rescue the whole family in to earn a bonus wave (<c>BonusWaveTable</c>), or null when
    ///     the game has no bonus waves (port only).
    /// </summary>
    public int? WholeFamilyRescuesForBonusWave { get; }

    /// <summary>The waves, wave 1 first. The arcade has 40.</summary>
    public ImmutableArray<WaveTableRow> Waves { get; }

    /// <summary>
    ///     Gets the table's row for a wave. A wave after the table's last gets the row of the matching wave among those that
    ///     repeat.
    /// </summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    public WaveTableRow GetParameters(int waveNumber)
    {
        var index = ResolveWave(waveNumber) - 1;
        return Waves[index];
    }

    /// <summary>Works out which row of the table a wave uses: its own up to the last, then the ones that repeat, over and over.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <returns>The wave number, from 1 to the table's last.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which subtracts 20 while the wave is over 40.</item>
    ///         <item>Disassembly: <c>$2B7C</c>.</item>
    ///     </list>
    /// </remarks>
    public int ResolveWave(int waveNumber)
    {
        var wave = Math.Max(1, waveNumber);
        while (wave > Waves.Length)
            wave -= RepeatedCount;

        return wave;
    }

    /// <summary>
    ///     Gets what is wrong with a table: no waves or too many, waves that are not numbered in order from 1 or cannot be played
    ///     (<see cref="WaveTableRow.GetProblems" />), or another number that is too small or too big.
    /// </summary>
    /// <param name="waves">The waves, wave 1 first.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat for ever after its last one.</param>
    /// <param name="wholeFamilyRescuesForBonusWave">How many whole family rescues in a row earn a bonus wave, or null.</param>
    /// <returns>A sentence for each problem, or nothing when a table can be made.</returns>
    public static IReadOnlyList<string> GetProblems(ImmutableArray<WaveTableRow> waves, int repeatedCount, int? wholeFamilyRescuesForBonusWave)
    {
        if (waves.IsDefaultOrEmpty)
            return ["There are no waves."];

        List<string> problems = [.. GetWaveProblems(waves)];
        if (waves.Length > WaveLimits.MostWaves)
            problems.Add($"There are {waves.Length} waves. The most there can be is {WaveLimits.MostWaves}.");

        AddLimitProblem(problems, nameof(RepeatedCount), repeatedCount, WaveLimits.GetForRepeatedCount(waves.Length));
        if (wholeFamilyRescuesForBonusWave is { } rescues)
            AddLimitProblem(problems, nameof(WholeFamilyRescuesForBonusWave), rescues, WaveLimits.WholeFamilyRescuesForBonusWave);

        return problems;
    }

    /// <summary>Gets what is wrong with the waves, each problem with the number of its wave in front.</summary>
    /// <param name="waves">The waves, wave 1 first.</param>
    private static IEnumerable<string> GetWaveProblems(ImmutableArray<WaveTableRow> waves)
    {
        for (var i = 0; i < waves.Length; i++)
        {
            var expectedWaveNumber = i + 1;
            var waveTableRow = waves[i];
            if (waveTableRow is null)
            {
                yield return $"Wave {expectedWaveNumber}: there is nothing in it.";
                continue;
            }

            if (waveTableRow.WaveNumber != expectedWaveNumber)
                yield return $"Wave {expectedWaveNumber}: {nameof(WaveTableRow.WaveNumber)} is {waveTableRow.WaveNumber}. The waves must be numbered in order from 1.";

            foreach (var problem in waveTableRow.GetProblems())
                yield return $"Wave {expectedWaveNumber}: {problem.Message}";
        }
    }

    /// <summary>Adds a problem when a number is too small or too big.</summary>
    /// <param name="problems">The problems found so far.</param>
    /// <param name="name">The number's name.</param>
    /// <param name="value">The number.</param>
    /// <param name="waveLimit">The number's limit.</param>
    private static void AddLimitProblem(List<string> problems, string name, int value, WaveLimit waveLimit)
    {
        if (!waveLimit.IsWithin(value))
            problems.Add($"{name} is {value}. It must be from {waveLimit.Minimum} to {waveLimit.Maximum}.");
    }
}
