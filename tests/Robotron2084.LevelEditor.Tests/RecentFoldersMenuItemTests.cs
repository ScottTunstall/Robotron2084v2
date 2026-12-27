using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The menu has the recent folders in order, and the key for each is its number.</summary>
public sealed class RecentFoldersMenuItemTests
{
    [Fact]
    public void EachFolder_HasItsNumberAsItsKey_AndItsPathAsItIs()
    {
        WindowThread.Run(() =>
        {
            var folderItems = GetFolderItems(CreateMenu(@"C:\my_waves", @"C:\two"));
            var accessTexts = folderItems.Select(folderItem => new AccessText { Text = (string)folderItem.Header }).ToArray();

            Assert.Equal(['1', '2'], accessTexts.Select(accessText => accessText.AccessKey));
            Assert.Equal([@"_1  C:\my__waves", @"_2  C:\two"], accessTexts.Select(accessText => accessText.Text));
        });
    }

    [Fact]
    public void PickingAFolder_SaysWhichItWas()
    {
        WindowThread.Run(() =>
        {
            var recentFoldersMenuItem = CreateMenu(@"C:\one", @"C:\my_waves");
            List<string> pickedPaths = [];
            recentFoldersMenuItem.FolderPicked += (_, folderPath) => pickedPaths.Add(folderPath);

            GetFolderItems(recentFoldersMenuItem)[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            Assert.Equal([@"C:\my_waves"], pickedPaths);
        });
    }

    [Fact]
    public void TheMenu_CanOnlyBeOpened_WhenThereAreFolders()
    {
        WindowThread.Run(() =>
        {
            var recentFoldersMenuItem = new RecentFoldersMenuItem();
            Assert.False(recentFoldersMenuItem.IsEnabled);

            recentFoldersMenuItem.SetFolders(new RecentFolders([@"C:\one", @"C:\two"]));
            Assert.True(recentFoldersMenuItem.IsEnabled);

            recentFoldersMenuItem.SetFolders(new RecentFolders([@"C:\three"]));
            Assert.Single(GetFolderItems(recentFoldersMenuItem));
        });
    }

    private static RecentFoldersMenuItem CreateMenu(params string[] folderPaths)
    {
        var recentFoldersMenuItem = new RecentFoldersMenuItem();
        recentFoldersMenuItem.SetFolders(new RecentFolders(folderPaths));
        return recentFoldersMenuItem;
    }

    private static MenuItem[] GetFolderItems(RecentFoldersMenuItem recentFoldersMenuItem)
    {
        return [.. recentFoldersMenuItem.Items.Cast<MenuItem>()];
    }
}
