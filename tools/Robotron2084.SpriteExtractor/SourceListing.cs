using System.Text.RegularExpressions;

namespace Robotron2084.SpriteExtractor;

/// <summary>Reads sprites out of the arcade's original 6809 source listings: their headers, and the bytes that follow them.</summary>
internal static class SourceListing
{
    /// <summary>The longest the header pattern may take on one line.</summary>
    private static readonly TimeSpan HeaderPatternTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Reads a line as a sprite header: a label, and its sprite's width in bytes and height in pixels.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The header, or null when the line is not one.</returns>
    public static (int Width, int Height, string Label)? TryParseHeader(string line)
    {
        Match m = Regex.Match(line, @"^\s*([A-Z][A-Z0-9]{0,9})\s+FCB\s+([0-9]{1,2}),([0-9]{1,2})(?=\s|$)", RegexOptions.None, HeaderPatternTimeout);
        if (!m.Success)
        {
            return null;
        }

        int w = int.Parse(m.Groups[2].Value);
        int h = int.Parse(m.Groups[3].Value);
        if (w < 1 || w > 16 || h < 1 || h > 32)
        {
            return null;
        }

        return (w, h, m.Groups[1].Value);
    }

    /// <summary>Collects w*h bytes for a header at lines[hi]. Handles the optional
    /// `FDB symbol` pointer (+ delta line) then data from the symbol definition.</summary>
    public static byte[]? CollectData(string[] lines, int hi, int expected)
    {
        int? start = FindDataStart(lines, hi);
        return start is null ? null : CollectDataFrom(lines, start.Value, expected);
    }

    private static byte[]? CollectDataFrom(string[] lines, int start, int expected)
    {
        List<byte> bytes = new(expected);
        for (int j = start; j < lines.Length; j++)
        {
            if (AppendLine(bytes, lines[j], expected))
            {
                return bytes.ToArray();
            }

            // Stop if we drift into another sprite header.
            if (IsHeaderWithData(lines[j]))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Finds the line where a header's data starts: the next line, or the definition of the symbol the next line points at.</summary>
    /// <returns>The line, or null when the symbol is never defined.</returns>
    private static int? FindDataStart(string[] lines, int hi)
    {
        int next = hi + 1;
        if (next >= lines.Length || GetPointedSymbol(lines[next]) is not { } symbol)
        {
            return next;
        }

        for (int j = next + 1; j < lines.Length; j++)
        {
            if (Tokenize(lines[j]).FirstOrDefault() == symbol)
            {
                return j;
            }
        }

        return null;
    }

    /// <summary>Gets the symbol a line points at, when the line is an <c>FDB</c> with nothing but a symbol after it.</summary>
    private static string? GetPointedSymbol(string line)
    {
        string[] t = Tokenize(line);
        return t.Length == 2 && t[0] == "FDB" && IsSymbol(t[1]) ? t[1] : null;
    }

    /// <summary>Adds the values on a line, if it has any, to the bytes collected so far.</summary>
    /// <returns>True when the bytes reach the count wanted.</returns>
    private static bool AppendLine(List<byte> bytes, string line, int expected)
    {
        int[]? values = DataValues(line, out bool isFdb);
        return values is not null && AppendValues(bytes, values, isFdb, expected);
    }

    private static bool IsHeaderWithData(string line) =>
        TryParseHeader(line) is not null && DataValues(line, out _) is not null;

    /// <summary>Adds a line's values to the bytes collected so far.</summary>
    /// <returns>True when the bytes reach the count wanted.</returns>
    private static bool AppendValues(List<byte> bytes, int[] values, bool isFdb, int expected)
    {
        foreach (int v in values)
        {
            bytes.Add((byte)(v & 0xFF));
            if (isFdb)
            {
                bytes.Add((byte)((v >> 8) & 0xFF));
            }

            if (bytes.Count == expected)
            {
                return true;
            }
        }

        return false;
    }

    private static int[]? DataValues(string line, out bool isFdb)
    {
        isFdb = false;
        string[] t = Tokenize(line);

        // The directive is the line's first word, or its second when the line starts with a label.
        int directive = Array.FindIndex(t, 0, Math.Min(2, t.Length), word => word is "FCB" or "FDB");
        if (directive < 0)
        {
            return null;
        }

        isFdb = t[directive] == "FDB";

        // The values end at the first word that is not a number, where the line's comment starts.
        int[] values = t.Skip(directive + 1)
            .SelectMany(token => token.Split(','))
            .TakeWhile(part => IsHex(part) || IsDecimal(part))
            .Select(ParseValue)
            .ToArray();
        return values.Length > 0 ? values : null;
    }

    private static string[] Tokenize(string line) =>
        line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool IsSymbol(string token) =>
        token.Length > 0 && token.Length <= 10 && char.IsUpper(token[0]) && token.All(c => char.IsUpper(c) || char.IsDigit(c));

    private static bool IsHex(string token) =>
        token.Length >= 2 && token[0] == '$' && token.Skip(1).All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f');

    private static bool IsDecimal(string token) => token.Length >= 1 && token.All(char.IsDigit);

    private static int ParseValue(string token) => token[0] == '$' ? Convert.ToInt32(token[1..], 16) : int.Parse(token);
}
