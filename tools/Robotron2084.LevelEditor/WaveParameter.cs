using System.Text.RegularExpressions;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One of the things a wave table says about a wave: a column of the grid.</summary>
/// <param name="Name">Its name, as it is in the file.</param>
/// <param name="ValueType">What kind of value it is: a whole number, a switch or an enum.</param>
/// <param name="WaveLimit">The smallest and the biggest it may be in its own game, or null when it is not a number.</param>
public sealed partial record WaveParameter(string Name, Type ValueType, WaveLimit? WaveLimit)
{
    /// <summary>Its name with a space between the words.</summary>
    public string Heading { get; } = WordStart().Replace(Name, " ");

    /// <summary>Gets a value spelt as the grid spells it, because a spreadsheet may change its capitals. Excel makes True into TRUE.</summary>
    /// <param name="text">The value.</param>
    /// <returns>The value, or the same text when it is not one.</returns>
    public string GetSameSpelling(string text)
    {
        return GetNamedValues().FirstOrDefault(value => value.Equals(text, StringComparison.OrdinalIgnoreCase)) ?? text;
    }

    /// <summary>Gets every value it can have, when they are words.</summary>
    private string[] GetNamedValues()
    {
        if (ValueType == typeof(bool))
            return [bool.TrueString, bool.FalseString];

        return ValueType.IsEnum ? Enum.GetNames(ValueType) : [];
    }

    /// <summary>The gap before each word of a name but the first.</summary>
    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordStart();
}
