using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>Waves as the text that a spreadsheet copies and pastes: a line of headings, then a line for each wave, with tabs between the values.</summary>
/// <param name="waveParameters">What each wave of the table says. The text has a column for each.</param>
public sealed class WaveSpreadsheetText(ImmutableArray<WaveParameter> waveParameters)
{
    private const char ColumnSeparator = '\t';

    /// <summary>The characters that may be in the text without being part of a value.</summary>
    private const string LayoutCharacters = "\t\r\n";

    /// <summary>What may end a line. The longest is first, so that it is not taken for two.</summary>
    private static readonly string[] LineEndings = ["\r\n", "\r", "\n"];

    /// <summary>Makes the text for some waves.</summary>
    /// <param name="waveRowViewModels">The waves, in the order to write them.</param>
    public string Write(IEnumerable<WaveRowViewModel> waveRowViewModels)
    {
        var headingLine = CreateLine(waveParameters.Select(waveParameter => waveParameter.Text.Label));
        var waveLines = waveRowViewModels.Select(waveRowViewModel => CreateLine(waveRowViewModel.GetTexts()));
        return string.Concat(waveLines.Prepend(headingLine).Select(line => line + Environment.NewLine));
    }

    /// <summary>Gets what stops a text being read as waves of this table.</summary>
    /// <remarks>
    ///     Empty lines and columns around the waves are left out. Nothing else is, so that no value is lost and no wave moves up
    ///     without a word. A value may still be wrong for the wave: that is marked in the grid.
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <returns>A sentence, or null when it can be read.</returns>
    public string? GetProblem(string text)
    {
        if (text.Any(character => char.IsControl(character) && !LayoutCharacters.Contains(character)))
            return "The copied rows have characters in them that cannot be read.";

        var lines = GetLines(text);
        if (lines.Length == 0)
            return "There are no copied rows.";

        if (lines is [{ Length: 1 }])
            return "Only one value was copied, not a row. Select a value in the grid to paste it there.";

        return GetHeadingProblem(GetNames(lines[0])) ?? GetWaveProblem(lines);
    }

    /// <summary>Reads the waves in a text that has no problem (<see cref="GetProblem" />). Its columns may be in any order.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The values of each wave, in the order of the table's parameters.</returns>
    public ImmutableArray<ImmutableArray<string>> Read(string text)
    {
        var lines = GetLines(text);
        var names = GetNames(lines[0]);
        var columnIndexes = waveParameters.Select(waveParameter => names.IndexOf(waveParameter.Name, StringComparer.OrdinalIgnoreCase)).ToArray();
        return [.. lines.Skip(1).Select(line => ReadWave(line, columnIndexes))];
    }

    private ImmutableArray<string> ReadWave(ImmutableArray<string> line, int[] columnIndexes)
    {
        return [.. waveParameters.Zip(columnIndexes, (waveParameter, columnIndex) => waveParameter.GetSameSpelling(line[columnIndex]))];
    }

    /// <summary>Gets what is wrong with the headings. They must be this table's, which is what keeps one game's waves out of the other's table.</summary>
    /// <param name="names">The headings (<see cref="GetName" />). One that is empty has no heading.</param>
    private string? GetHeadingProblem(ImmutableArray<string> names)
    {
        var headingNames = names.Where(name => name.Length > 0).ToArray();
        var missingHeadings = GetHeadingsNotIn(headingNames);
        if (missingHeadings.Length == waveParameters.Length)
            return "The first copied row must be the headings.";

        if (missingHeadings.Length > 0)
            return $"The copied rows do not have every column of this table. Missing: {string.Join(", ", missingHeadings)}.";

        var tableNames = waveParameters.Select(waveParameter => waveParameter.Name);
        var unknownNames = headingNames.Except(tableNames, StringComparer.OrdinalIgnoreCase).ToArray();
        if (unknownNames.Length > 0)
            return $"The copied rows have columns that this table does not have: {string.Join(", ", unknownNames)}.";

        var repeatedNames = headingNames.CountBy(name => name, StringComparer.OrdinalIgnoreCase).Where(count => count.Value > 1).Select(count => count.Key).ToArray();
        if (repeatedNames.Length > 0)
            return $"The copied rows have more than one column called: {string.Join(", ", waveParameters.Where(waveParameter => repeatedNames.Contains(waveParameter.Name)).Select(waveParameter => waveParameter.Text.Label))}.";

        return null;
    }

    private string[] GetHeadingsNotIn(string[] names)
    {
        var missingParameters = waveParameters.Where(waveParameter => !names.Contains(waveParameter.Name, StringComparer.OrdinalIgnoreCase));
        return [.. missingParameters.Select(waveParameter => waveParameter.Text.Label)];
    }

    /// <summary>Gets what is wrong with the lines after the headings, whatever their values are.</summary>
    /// <param name="lines">All the lines. The headings are first, and nothing is wrong with them.</param>
    private static string? GetWaveProblem(ImmutableArray<ImmutableArray<string>> lines)
    {
        var headings = lines[0];
        var waveLines = lines[1..];
        if (waveLines.Length == 0)
            return "Only the headings were copied. Copy them together with the rows.";

        if (waveLines.Any(IsEmpty))
            return "There is an empty row among the copied rows. Take it out, so that the rows below it go where you expect.";

        if (waveLines.Any(line => line.Length != headings.Length))
            return "Every copied row must have a value for each heading.";

        if (waveLines.Any(line => line.Where((column, i) => column.Length > 0 && headings[i].Length == 0).Any()))
            return "The copied rows have values in a column with no heading.";

        return null;
    }

    /// <summary>Splits a text into lines, and each line into its columns. The empty lines before the headings and after the last wave are left out.</summary>
    private static ImmutableArray<ImmutableArray<string>> GetLines(string text)
    {
        var lines = text.Split(LineEndings, StringSplitOptions.None).Select(GetColumns).ToArray();
        var firstIndex = Array.FindIndex(lines, line => !IsEmpty(line));
        if (firstIndex < 0)
            return [];

        var lastIndex = Array.FindLastIndex(lines, line => !IsEmpty(line));
        return [.. lines[firstIndex..(lastIndex + 1)]];
    }

    private static ImmutableArray<string> GetColumns(string line)
    {
        return [.. line.Split(ColumnSeparator).Select(column => column.Trim())];
    }

    private static bool IsEmpty(ImmutableArray<string> line)
    {
        return line.All(column => column.Length == 0);
    }

    private ImmutableArray<string> GetNames(ImmutableArray<string> headings)
    {
        return [.. headings.Select(GetName)];
    }

    /// <summary>Gets the name in the file of the value a heading is for. The heading may be what the grid calls it or its name in the file, with or without spaces.</summary>
    /// <param name="heading">The heading.</param>
    /// <returns>The name, or the same heading when it is not for any value of this table.</returns>
    private string GetName(string heading)
    {
        return waveParameters.FirstOrDefault(waveParameter => IsSameHeading(heading, waveParameter.Text.Label) || IsSameHeading(heading, waveParameter.Name))?.Name ?? heading;
    }

    private static bool IsSameHeading(string heading, string otherHeading)
    {
        return heading.Replace(" ", "").Equals(otherHeading.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Joins the columns of a line. A tab or the like that was typed in one becomes a space, so that it cannot move the others along.</summary>
    private static string CreateLine(IEnumerable<string> columns)
    {
        return string.Join(ColumnSeparator, columns.Select(ReplaceControlCharacters));
    }

    private static string ReplaceControlCharacters(string column)
    {
        return string.Concat(column.Select(GetPrintable));
    }

    private static char GetPrintable(char character)
    {
        return char.IsControl(character) ? ' ' : character;
    }
}
