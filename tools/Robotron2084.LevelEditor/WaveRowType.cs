using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>What the editor needs to know about one game's waves: what each says, how to make one, and how to check it.</summary>
/// <remarks>
///     CLASSIC's waves and EXTENDED's are different types with nothing in common, so the grid works from this. The parameters are
///     taken from the type, so one that is added to it gets a column with no change to the editor.
/// </remarks>
public sealed class WaveRowType
{
    private readonly Func<object, IReadOnlyList<WaveProblem>> _getProblems;
    private readonly Type _type;

    private WaveRowType(Type type, Func<object, IReadOnlyList<WaveProblem>> getProblems)
    {
        _type = type;
        _getProblems = getProblems;
        Parameters = [.. type.GetConstructors().Single().GetParameters().Select(parameter => new WaveParameter(parameter.Name!, parameter.ParameterType))];
    }

    /// <summary>What a wave says, in the order the file has it.</summary>
    public ImmutableArray<WaveParameter> Parameters { get; }

    /// <summary>Describes a game's waves.</summary>
    /// <typeparam name="TRow">The type of a wave.</typeparam>
    /// <param name="getProblems">Gets what the game finds wrong with a wave.</param>
    public static WaveRowType Create<TRow>(Func<TRow, IReadOnlyList<WaveProblem>> getProblems) where TRow : class
    {
        return new WaveRowType(typeof(TRow), wave => getProblems((TRow)wave));
    }

    /// <summary>Gets a parameter's value in a wave, as the text the grid shows.</summary>
    /// <param name="wave">The wave.</param>
    /// <param name="parameterName">The parameter's name.</param>
    public string GetText(object wave, string parameterName)
    {
        return _type.GetProperty(parameterName)!.GetValue(wave)!.ToString()!;
    }

    /// <summary>Makes a wave from its values.</summary>
    /// <param name="values">A value for each of the parameters, in the order of <see cref="Parameters" />.</param>
    public object CreateWave(IEnumerable<object?> values)
    {
        return Activator.CreateInstance(_type, values.ToArray())!;
    }

    /// <summary>Gets what the game finds wrong with a wave.</summary>
    /// <param name="wave">The wave.</param>
    /// <returns>The problems, or nothing when the wave can be played.</returns>
    public IReadOnlyList<WaveProblem> GetProblems(object wave)
    {
        return _getProblems(wave);
    }
}
