using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>Waves as the text that a spreadsheet copies and pastes: a line of headings, then a line for each wave, with tabs between the values.</summary>
/// <param name="waveParameters">What each wave of the table says. The text has a column for each.</param>
public sealed class WaveSpreadsheetText(ImmutableArray<WaveParameter> waveParameters)
{
    private const char ColumnSeparator = '\t';

    /// <summary>Makes the text for some waves.</summary>
    /// <param name="waveRowViewModels">The waves, in the order to write them.</param>
    public string Write(IEnumerable<WaveRowViewModel> waveRowViewModels)
    {
        var headingLine = CreateLine(waveParameters.Select(waveParameter => waveParameter.Heading));
        var waveLines = waveRowViewModels.Select(waveRowViewModel => CreateLine(waveRowViewModel.GetTexts()));
        return string.Concat(waveLines.Prepend(headingLine).Select(line => line + Environment.NewLine));
    }

    /// <summary>Gets what stops a text being read as waves of this table.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A sentence, or null when it can be read. The values may still be wrong.</returns>
    public string? GetProblem(string text)
    {
        var lines = GetLines(text);
        if (lines.Length == 0)
            return "There are no copied rows.";

        var names = GetNames(lines[0]);
        if (GetHeadingProblem(names) is { } headingProblem)
            return headingProblem;

        if (lines.Length == 1)
            return "Only the headings were copied. Copy them together with the rows.";

        if (lines.Any(line => line.Length != names.Length))
            return "Every copied row must have a value for each heading.";

        return null;
    }

    /// <summary>Reads the waves in a text that has no problem (<see cref="GetProblem" />). Its columns may be in any order, and one with no heading is left out.</summary>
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
    /// <param name="names">The headings, without their spaces.</param>
    private string? GetHeadingProblem(ImmutableArray<string> names)
    {
        var missingHeadings = waveParameters
            .Where(waveParameter => !names.Contains(waveParameter.Name, StringComparer.OrdinalIgnoreCase))
            .Select(waveParameter => waveParameter.Heading)
            .ToArray();
        if (missingHeadings.Length == waveParameters.Length)
            return "The first copied row must be the headings.";

        if (missingHeadings.Length > 0)
            return $"The copied rows do not have every column of this table. Missing: {string.Join(", ", missingHeadings)}.";

        if (names.Count(name => name.Length > 0) > waveParameters.Length)
            return "The copied rows have columns that this table does not have, or the same one twice.";

        return null;
    }

    /// <summary>Splits a text into lines, and each line into its columns. Empty lines are left out.</summary>
    private static ImmutableArray<ImmutableArray<string>> GetLines(string text)
    {
        var lines = text.Split(['\r', '\n']).Where(line => !string.IsNullOrWhiteSpace(line));
        return [.. lines.Select(line => line.Split(ColumnSeparator).Select(column => column.Trim()).ToImmutableArray())];
    }

    private static ImmutableArray<string> GetNames(ImmutableArray<string> headings)
    {
        return [.. headings.Select(heading => heading.Replace(" ", ""))];
    }

    /// <summary>Joins the columns of a line. A tab that was typed in one becomes a space, so that it cannot move the others along.</summary>
    private static string CreateLine(IEnumerable<string> columns)
    {
        return string.Join(ColumnSeparator, columns.Select(column => column.Replace(ColumnSeparator, ' ')));
    }
}
