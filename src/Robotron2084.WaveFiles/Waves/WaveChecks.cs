using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Checks that numbers in a wave can be played. It is given the numbers, their names and their limits, and knows nothing about either game's waves.</summary>
internal static class WaveChecks
{
    /// <summary>Gets a problem for each number that is too small or too big.</summary>
    /// <param name="numbers">The numbers, with their names.</param>
    /// <param name="getWaveLimit">Gets the limit of a number, by its name.</param>
    public static IReadOnlyList<WaveProblem> GetLimitProblems(IEnumerable<(string Name, int Value)> numbers, Func<string, WaveLimit> getWaveLimit)
    {
        List<WaveProblem> problems = [];
        foreach (var (name, value) in numbers)
        {
            if (getWaveLimit(name).GetProblem(name, value) is { } problem)
                problems.Add(new WaveProblem(problem, [name]));
        }

        return problems;
    }

    /// <summary>Gets a problem when the family is more than there is room for.</summary>
    /// <param name="familyCount">How many family members there are, all kinds together.</param>
    /// <param name="mostFamilyMembers">The most there may be.</param>
    /// <param name="parameterNames">The names of the numbers that add up to it.</param>
    public static IEnumerable<WaveProblem> GetFamilyProblems(int familyCount, int mostFamilyMembers, ImmutableArray<string> parameterNames)
    {
        if (familyCount > mostFamilyMembers)
            yield return new WaveProblem($"The family is {familyCount}. There is only room for {mostFamilyMembers}.", parameterNames);
    }

    /// <summary>Gets a problem when everything together is more than there is room for.</summary>
    /// <param name="countAtStart">How much is on the playfield as the wave starts.</param>
    /// <param name="mostAtStart">The most there may be.</param>
    /// <param name="parameterNames">The names of the numbers that add up to it.</param>
    public static IEnumerable<WaveProblem> GetCrowdingProblems(int countAtStart, int mostAtStart, ImmutableArray<string> parameterNames)
    {
        if (countAtStart > mostAtStart)
            yield return new WaveProblem(
                $"There are {countAtStart} robots, electrodes and family members at the start. There is only room for {mostAtStart}.",
                parameterNames);
    }
}
