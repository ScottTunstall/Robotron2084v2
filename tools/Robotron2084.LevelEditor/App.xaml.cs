using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>The level editor: shows the game's wave tables in grids, to be changed and saved for the game to read.</summary>
public partial class App : Application
{
    /// <summary>Opens the editor's window.</summary>
    /// <param name="e">What the editor was started with. It is not used.</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var recentFoldersStore = new RecentFoldersStore(RecentFoldersStore.DefaultFilePath);
        new MainWindow(recentFoldersStore).Show();
    }
}
