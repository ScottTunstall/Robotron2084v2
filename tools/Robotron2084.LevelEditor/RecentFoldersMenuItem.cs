using System.Windows.Controls;

namespace Robotron2084.LevelEditor;

/// <summary>The part of the File menu that lists the recent folders, each with its number as the key that picks it.</summary>
public sealed class RecentFoldersMenuItem : MenuItem
{
    /// <summary>Makes the menu, with no folders in it.</summary>
    public RecentFoldersMenuItem()
    {
        Header = "_Recent folders";
        SetFolders(RecentFolders.Empty);
    }

    /// <summary>Raised when a folder is picked, with its path.</summary>
    public event EventHandler<string>? FolderPicked;

    /// <summary>Shows a list of folders in place of the one before. The menu cannot be opened when there are none.</summary>
    /// <param name="recentFolders">The folders.</param>
    public void SetFolders(RecentFolders recentFolders)
    {
        Items.Clear();
        for (var i = 0; i < recentFolders.FolderPaths.Length; i++)
            Items.Add(CreateFolderItem(i + 1, recentFolders.FolderPaths[i]));

        IsEnabled = Items.Count > 0;
    }

    private MenuItem CreateFolderItem(int number, string folderPath)
    {
        // A menu takes the letter after a single underscore for the key, so the path's own are doubled to be shown as they are.
        var shownPath = folderPath.Replace("_", "__");
        var folderItem = new MenuItem { Header = $"_{number}  {shownPath}" };
        folderItem.Click += (_, _) => FolderPicked?.Invoke(this, folderPath);
        return folderItem;
    }
}
