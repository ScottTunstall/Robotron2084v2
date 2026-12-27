using System.Collections.Immutable;
using System.Reflection;
using System.Text.RegularExpressions;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>What the editor needs to know about one game's waves: what each says, how to make one, and how to check it.</summary>
/// <remarks>
///     CLASSIC's waves and EXTENDED's are different types with nothing in common, so the grid works from this. The parameters are
///     taken from the type, so one that is added to it gets a column with no change to the editor.
/// </remarks>
public sealed partial class WaveRowType
{
    private readonly Func<object, IReadOnlyList<WaveProblem>> _getProblems;

    /// <summary>What a wave says, in the order the file has it, which is the order a wave is made from.</summary>
    private readonly ImmutableArray<WaveParameter> _parametersInFileOrder;

    private readonly Type _type;

    private WaveRowType(Type type, Func<object, IReadOnlyList<WaveProblem>> getProblems, Func<string, WaveLimit> getWaveLimit, Func<string, WaveParameterText?> findText,
        ImmutableArray<string> firstParameterNames, ImmutableArray<WaveParameterSwitch> switches)
    {
        _type = type;
        _getProblems = getProblems;
        _parametersInFileOrder = [.. type.GetConstructors().Single().GetParameters().Select(parameter => CreateParameter(parameter, getWaveLimit, findText))];
        var firstParameters = firstParameterNames.Select(name => _parametersInFileOrder.Single(waveParameter => waveParameter.Name == name)).ToArray();
        Parameters = [.. firstParameters, .. _parametersInFileOrder.Except(firstParameters)];
        Switches = switches;
    }

    /// <summary>What a wave says, in the order the grid shows it.</summary>
    public ImmutableArray<WaveParameter> Parameters { get; }

    /// <summary>The switches that say whether another value can be changed.</summary>
    public ImmutableArray<WaveParameterSwitch> Switches { get; }

    /// <summary>Describes a game's waves.</summary>
    /// <typeparam name="TRow">The type of a wave.</typeparam>
    /// <param name="getProblems">Gets what the game finds wrong with a wave.</param>
    /// <param name="getWaveLimit">Gets the game's limit of a number, by its name.</param>
    /// <param name="findText">Finds what to say about something in a wave, by its name. One with nothing to say gets its name with spaces in it.</param>
    /// <param name="firstParameterNames">The names of the values to show first, in order. The others follow in the order the file has them.</param>
    /// <param name="switches">The switches that say whether another value can be changed.</param>
    public static WaveRowType Create<TRow>(Func<TRow, IReadOnlyList<WaveProblem>> getProblems, Func<string, WaveLimit> getWaveLimit, Func<string, WaveParameterText?> findText,
        ImmutableArray<string> firstParameterNames, ImmutableArray<WaveParameterSwitch> switches)
        where TRow : class
    {
        return new WaveRowType(typeof(TRow), wave => getProblems((TRow)wave), getWaveLimit, findText, firstParameterNames, switches);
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
        var valuesByName = Parameters.Zip(values).ToDictionary(pair => pair.First.Name, pair => pair.Second);
        var valuesInFileOrder = _parametersInFileOrder.Select(waveParameter => valuesByName[waveParameter.Name]).ToArray();
        return Activator.CreateInstance(_type, valuesInFileOrder)!;
    }

    /// <summary>Gets what the game finds wrong with a wave.</summary>
    /// <param name="wave">The wave.</param>
    /// <returns>The problems, or nothing when the wave can be played.</returns>
    public IReadOnlyList<WaveProblem> GetProblems(object wave)
    {
        return _getProblems(wave);
    }

    private static WaveParameter CreateParameter(ParameterInfo parameter, Func<string, WaveLimit> getWaveLimit, Func<string, WaveParameterText?> findText)
    {
        WaveLimit? waveLimit = null;
        if (parameter.ParameterType == typeof(int))
            waveLimit = getWaveLimit(parameter.Name!);

        var text = findText(parameter.Name!) ?? new WaveParameterText(WordStart().Replace(parameter.Name!, " "), "");
        return new WaveParameter(parameter.Name!, parameter.ParameterType, waveLimit, text);
    }

    /// <summary>The gap before each word of a name but the first.</summary>
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordStart();
}
