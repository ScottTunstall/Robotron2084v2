using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Checks that numbers in a wave can be played. It is given numbers and names, and knows nothing about either game's waves.</summary>
internal static class WaveChecks
{
    /// <summary>Gets a problem for each number that is too small or too big (<see cref="WaveLimits" />).</summary>
    /// <param name="numbers">The numbers, with their names.</param>
    public static IReadOnlyList<WaveProblem> GetLimitProblems(IEnumerable<(string Name, int Value)> numbers)
    {
        List<WaveProblem> problems = [];
        foreach (var (name, value) in numbers)
        {
            if (WaveLimits.Get(name).GetProblem(name, value) is { } problem)
                problems.Add(new WaveProblem(problem, [name]));
        }

        return problems;
    }

    /// <summary>Gets a problem when the family is more than there is room for.</summary>
    /// <param name="familyCount">How many family members there are, all kinds together.</param>
    /// <param name="parameterNames">The names of the numbers that add up to it.</param>
    public static IEnumerable<WaveProblem> GetFamilyProblems(int familyCount, ImmutableArray<string> parameterNames)
    {
        if (familyCount > WaveLimits.MostFamilyMembers)
            yield return new WaveProblem($"The family is {familyCount}. There is only room for {WaveLimits.MostFamilyMembers}.", parameterNames);
    }

    /// <summary>Gets a problem when everything together is more than there is room for.</summary>
    /// <param name="countAtStart">How much is on the playfield as the wave starts.</param>
    /// <param name="parameterNames">The names of the numbers that add up to it.</param>
    public static IEnumerable<WaveProblem> GetCrowdingProblems(int countAtStart, ImmutableArray<string> parameterNames)
    {
        if (countAtStart > WaveLimits.MostOnPlayfieldAtStart)
            yield return new WaveProblem(
                $"There are {countAtStart} robots, electrodes and family members at the start. There is only room for {WaveLimits.MostOnPlayfieldAtStart}.",
                parameterNames);
    }
}
