using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>The rules every table of waves keeps to, whatever is in a wave: how the waves are numbered, and which of them repeat.</summary>
internal static class WaveTableChecks
{
    /// <summary>Works out which wave of a table a wave number plays: its own up to the last, then the ones that repeat, over and over.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <param name="waveCount">How many waves the table has.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat.</param>
    /// <returns>The wave number, from 1 to the table's last.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which subtracts 20 while the wave is over 40.</item>
    ///         <item>Disassembly: <c>$2B7C</c>.</item>
    ///     </list>
    /// </remarks>
    public static int ResolveWave(int waveNumber, int waveCount, int repeatedCount)
    {
        var wave = Math.Max(1, waveNumber);
        while (wave > waveCount)
            wave -= repeatedCount;

        return wave;
    }

    /// <summary>Gets what is wrong with a table: no waves or too many, waves out of order or that cannot be played, or a repeat count it cannot have.</summary>
    /// <param name="waves">Each wave's number and what is wrong with it, or null for one with nothing in it. Wave 1 is first.</param>
    /// <param name="mostWaves">The most waves the table may have.</param>
    /// <param name="repeatedCountName">The repeat count's name.</param>
    /// <param name="repeatedCount">How many waves at the end of the table repeat.</param>
    /// <returns>A sentence for each problem, or nothing when the table can be played.</returns>
    public static IReadOnlyList<string> GetProblems(IReadOnlyList<(int WaveNumber, IReadOnlyList<WaveProblem> Problems)?> waves, int mostWaves, string repeatedCountName, int repeatedCount)
    {
        if (waves.Count == 0)
            return ["There are no waves."];

        List<string> problems = [];
        for (var i = 0; i < waves.Count; i++)
            problems.AddRange(GetWaveProblems(waves[i], i + 1));

        if (waves.Count > mostWaves)
            problems.Add($"There are {waves.Count} waves. The most there can be is {mostWaves}.");

        if (WaveLimit.CreateForRepeatedCount(waves.Count).GetProblem(repeatedCountName, repeatedCount) is { } repeatedCountProblem)
            problems.Add(repeatedCountProblem);

        return problems;
    }

    /// <summary>Gets what is wrong with a wave, each problem with the wave's number in front.</summary>
    /// <param name="wave">The number the wave says it has and what is wrong with it, or null when there is nothing in it.</param>
    /// <param name="expectedWaveNumber">The number it should have, by its place in the table.</param>
    private static IEnumerable<string> GetWaveProblems((int WaveNumber, IReadOnlyList<WaveProblem> Problems)? wave, int expectedWaveNumber)
    {
        if (wave is not { } checkedWave)
        {
            yield return $"Wave {expectedWaveNumber}: there is nothing in it.";
            yield break;
        }

        if (checkedWave.WaveNumber != expectedWaveNumber)
            yield return $"Wave {expectedWaveNumber}: WaveNumber is {checkedWave.WaveNumber}. The waves must be numbered in order from 1.";

        foreach (var problem in checkedWave.Problems)
            yield return $"Wave {expectedWaveNumber}: {problem.Message}";
    }
}
