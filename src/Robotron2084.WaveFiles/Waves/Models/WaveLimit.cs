namespace Robotron2084.Waves.Models;

/// <summary>The smallest and the biggest a number in a wave table may be.</summary>
/// <param name="Minimum">The smallest.</param>
/// <param name="Maximum">The biggest.</param>
public readonly record struct WaveLimit(int Minimum, int Maximum)
{
    /// <summary>Says whether a number is allowed.</summary>
    /// <param name="value">The number.</param>
    public bool IsWithin(int value)
    {
        return value >= Minimum && value <= Maximum;
    }

    /// <summary>Gets what is wrong with a number.</summary>
    /// <param name="name">The number's name.</param>
    /// <param name="value">The number.</param>
    /// <returns>A sentence, or null when it is allowed.</returns>
    public string? GetProblem(string name, int value)
    {
        return IsWithin(value) ? null : $"{name} is {value}. It must be from {Minimum} to {Maximum}.";
    }
}
