namespace Robotron2084.Audio;

/// <summary>The folders of <c>Content/Speech/</c>: one for each robot that speaks, and one for the game's own speech.</summary>
/// <remarks>Port only: the arcade has no speech sound chip.</remarks>
public static class SpeechFolders
{
    /// <summary>The folder of the Berzerk robot's speech lines: one word in each file.</summary>
    public const string Berzerk = "Berzerk";

    /// <summary>The folder of the game's own speech lines, which no robot says.</summary>
    public const string Game = "Game";

    /// <summary>The folder of Gorf's speech lines.</summary>
    public const string Gorf = "GORF";

    /// <summary>Gets the names of the speech lines in a folder, in the order of <see cref="SpeechLinePaths" />.</summary>
    /// <param name="folder">The folder under <c>Content/Speech/</c>.</param>
    /// <returns>The names, in capitals: each file's name without its extension.</returns>
    public static IReadOnlyList<string> GetLineNames(string folder)
    {
        return [.. GetLinePaths(folder).Select(path => Path.GetFileName(path).ToUpperInvariant())];
    }

    /// <summary>Gets the content paths of the speech lines in a folder, in the order of <see cref="SpeechLinePaths" />.</summary>
    /// <param name="folder">The folder under <c>Content/Speech/</c>.</param>
    public static IEnumerable<string> GetLinePaths(string folder)
    {
        var folderStart = $"Speech/{folder}/";
        return SpeechLinePaths.All.Where(path => path.StartsWith(folderStart, StringComparison.Ordinal));
    }
}
