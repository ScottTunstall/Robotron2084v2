namespace Robotron2084.Persistence;

/// <summary>Reads the text of an INI file, which is how the game keeps its settings and its controls.</summary>
internal static class IniFile
{
    /// <summary>Gets every <c>name=value</c> line of a file, with the section it is in. Blank lines and comments are left out.</summary>
    /// <param name="lines">The file's lines.</param>
    /// <returns>Each entry's section and name in lower case, and its value as written, trimmed.</returns>
    public static List<(string Section, string Name, string Value)> GetEntries(IEnumerable<string> lines)
    {
        var entries = new List<(string Section, string Name, string Value)>();
        var section = string.Empty;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (GetSection(line) is { } newSection)
            {
                section = newSection;
                continue;
            }

            if (GetEntry(section, line) is { } entry)
                entries.Add(entry);
        }

        return entries;
    }

    /// <summary>Gets the section that a line starts.</summary>
    /// <param name="line">The line, trimmed.</param>
    /// <returns>The section's name in lower case, or null when the line does not start a section.</returns>
    private static string? GetSection(string line)
    {
        return line.StartsWith('[') && line.EndsWith(']') ? line[1..^1].Trim().ToLowerInvariant() : null;
    }

    /// <summary>Gets the entry on a line.</summary>
    /// <param name="section">The section the line is in.</param>
    /// <param name="line">The line, trimmed.</param>
    /// <returns>The entry, or null when the line is blank, is a comment or gives no value to a name.</returns>
    private static (string Section, string Name, string Value)? GetEntry(string section, string line)
    {
        if (line.StartsWith(';') || line.StartsWith('#'))
            return null;

        var separator = line.IndexOf('=');
        if (separator <= 0)
            return null;

        var name = line[..separator].Trim().ToLowerInvariant();
        var value = line[(separator + 1)..].Trim();
        return (section, name, value);
    }
}
