using System.Collections.Immutable;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One of the things a wave table says about a wave: a column of the grid.</summary>
/// <param name="Name">Its name, as it is in the file and in <see cref="WaveTableRow" />.</param>
/// <param name="ValueType">What kind of value it is: a whole number, a switch or an enum.</param>
/// <remarks>The list is taken from <see cref="WaveTableRow" />, so one that is added there gets a column here with no change to the editor.</remarks>
public sealed record WaveParameter(string Name, Type ValueType)
{
    /// <summary>Every parameter, in the order <see cref="WaveTableRow" /> has them.</summary>
    public static readonly ImmutableArray<WaveParameter> All =
        [.. typeof(WaveTableRow).GetConstructors().Single().GetParameters().Select(parameter => new WaveParameter(parameter.Name!, parameter.ParameterType))];

    /// <summary>Gets the parameter's value in a wave, as the text the grid shows.</summary>
    /// <param name="waveTableRow">The wave.</param>
    public string GetText(WaveTableRow waveTableRow)
    {
        return typeof(WaveTableRow).GetProperty(Name)!.GetValue(waveTableRow)!.ToString()!;
    }

    /// <summary>Makes a wave from its values.</summary>
    /// <param name="values">A value for each of the parameters, in the order of <see cref="All" />.</param>
    public static WaveTableRow CreateRow(IEnumerable<object?> values)
    {
        return (WaveTableRow)Activator.CreateInstance(typeof(WaveTableRow), values.ToArray())!;
    }
}
