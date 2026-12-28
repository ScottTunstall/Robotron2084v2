using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>The waves of an EXTENDED game, and what is the same for all of them.</summary>
/// <remarks>
///     One player and two players together each have a table of their own (<c>WaveTables</c>), kept in a file whose names are the
///     names of the properties here and in <see cref="ExtendedWaveTableRow" /> (<see cref="WaveTableFile" />). It has nothing in common
///     with <see cref="ClassicWaves" />.
/// </remarks>
public sealed class ExtendedWaves
{
    /// <summary>Makes a table from its waves.</summary>
    /// <param name="waves">The waves, wave 1 first.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat for ever after its last one.</param>
    /// <exception cref="ArgumentException">
    ///     Something is wrong with the table (<see cref="GetProblems" />). The message lists all of it.
    /// </exception>
    public ExtendedWaves(ImmutableArray<ExtendedWaveTableRow> waves, int repeatedCount)
    {
        var problems = GetProblems(waves, repeatedCount);
        if (problems.Count > 0)
            throw new ArgumentException(string.Join(Environment.NewLine, problems));

        Waves = waves;
        RepeatedCount = repeatedCount;
    }

    /// <summary>How many waves at the end of the table repeat for ever after its last one. The arcade's number is 20.</summary>
    public int RepeatedCount { get; }

    /// <summary>The waves, wave 1 first.</summary>
    public ImmutableArray<ExtendedWaveTableRow> Waves { get; }

    /// <summary>
    ///     Gets the table's row for a wave. A wave after the table's last gets the row of the matching wave among those that
    ///     repeat.
    /// </summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    public ExtendedWaveTableRow GetParameters(int waveNumber)
    {
        var index = ResolveWave(waveNumber) - 1;
        return Waves[index];
    }

    /// <summary>Gets the number of the first wave with robots that come in through doors, or null when no wave has any.</summary>
    public int? GetFirstWaveWithDoors()
    {
        return Waves.FirstOrDefault(wave => wave.HasRobotsHeldBack())?.WaveNumber;
    }

    /// <summary>Works out which row of the table a wave uses: its own up to the last, then the ones that repeat, over and over.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <returns>The wave number, from 1 to the table's last.</returns>
    public int ResolveWave(int waveNumber)
    {
        return WaveTableChecks.ResolveWave(waveNumber, Waves.Length, RepeatedCount);
    }

    /// <summary>
    ///     Gets what is wrong with a table: no waves or too many, waves that are not numbered in order from 1 or cannot be played
    ///     (<see cref="ExtendedWaveTableRow.GetProblems" />), or a repeat count that is too small or too big.
    /// </summary>
    /// <param name="waves">The waves, wave 1 first.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat for ever after its last one.</param>
    /// <returns>A sentence for each problem, or nothing when a table can be made.</returns>
    public static IReadOnlyList<string> GetProblems(ImmutableArray<ExtendedWaveTableRow> waves, int repeatedCount)
    {
        List<(int WaveNumber, IReadOnlyList<WaveProblem> Problems)?> checkedWaves = [];
        if (!waves.IsDefault)
            checkedWaves.AddRange(waves.Select(CheckWave));

        return WaveTableChecks.GetProblems(checkedWaves, ExtendedWaveLimits.MostWaves, nameof(RepeatedCount), repeatedCount);
    }

    /// <summary>Gets a wave's number and what is wrong with it, or null when there is nothing in it, as there can be in a file.</summary>
    /// <param name="wave">The wave.</param>
    private static (int WaveNumber, IReadOnlyList<WaveProblem> Problems)? CheckWave(ExtendedWaveTableRow? wave)
    {
        if (wave is null)
            return null;

        return (wave.WaveNumber, wave.GetProblems());
    }
}
