using System.Collections.Immutable;
using System.IO;

namespace Robotron2084.LevelEditor;

/// <summary>The folders of wave tables that were loaded last. It is never changed: adding a folder makes a new list.</summary>
public sealed class RecentFolders
{
    /// <summary>The most folders the list holds.</summary>
    public const int MostFolders = 5;

    /// <summary>A list with no folders in it.</summary>
    public static readonly RecentFolders Empty = new([]);

    /// <summary>Makes a list. Anything that is not a whole path to a folder, or that is there twice, is left out, and so are any past the most it holds.</summary>
    /// <param name="folderPaths">The folders, with the one loaded last first.</param>
    public RecentFolders(IEnumerable<string?> folderPaths)
    {
        var usablePaths = folderPaths.OfType<string>().Where(IsUsable).Select(GetPlainPath);
        FolderPaths = [.. usablePaths.Distinct(StringComparer.OrdinalIgnoreCase).Take(MostFolders)];
    }

    /// <summary>The folders, with the one loaded last first.</summary>
    public ImmutableArray<string> FolderPaths { get; }

    /// <summary>Makes a list with a folder at the top. If it was already in the list, it moves up.</summary>
    /// <param name="folderPath">The whole path of the folder.</param>
    public RecentFolders CreateWithFirst(string folderPath)
    {
        return new RecentFolders(FolderPaths.Prepend(folderPath));
    }

    /// <summary>Gets a path in its plainest form, so that a folder is known to be the same one however its path was written.</summary>
    private static string GetPlainPath(string folderPath)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
    }

    private static bool IsUsable(string folderPath)
    {
        return Path.IsPathFullyQualified(folderPath) && folderPath.IndexOfAny(Path.GetInvalidPathChars()) < 0;
    }
}
