using Robotron2084.Waves.Models;

namespace Robotron2084.Startup;

/// <summary>Words the question the player is asked when wave tables cannot be loaded: whether to put their files back as they came with the game.</summary>
public static class RevertWaveTablesQuestion
{
    /// <summary>The most lines each file's fault is given, so that the question and its buttons always fit on the screen.</summary>
    internal const int MostLinesPerFault = 6;

    /// <summary>Gets the question.</summary>
    /// <param name="waveTableFaults">The files that cannot be loaded, at least one.</param>
    public static string GetText(IReadOnlyList<WaveTableFault> waveTableFaults)
    {
        var files = "this file";
        if (waveTableFaults.Count > 1)
            files = $"these {waveTableFaults.Count} files";

        var paragraphs = waveTableFaults.Select(GetShortenedMessage)
            .Append($"Would you like to revert {files} to the waves the game came with? Any changes made to {files} will be lost.")
            .Append("If you choose NO, nothing is changed and the game closes.");
        return string.Join(Environment.NewLine + Environment.NewLine, paragraphs);
    }

    /// <summary>Gets a fault's message, with the lines there is no room for left out and counted.</summary>
    /// <param name="waveTableFault">The fault.</param>
    private static string GetShortenedMessage(WaveTableFault waveTableFault)
    {
        var lines = waveTableFault.Message.Split(Environment.NewLine);
        if (lines.Length <= MostLinesPerFault)
            return waveTableFault.Message;

        var shownLines = lines.Take(MostLinesPerFault);
        var leftOutCount = lines.Length - MostLinesPerFault;
        return string.Join(Environment.NewLine, shownLines.Append($"... and {leftOutCount} more."));
    }
}
