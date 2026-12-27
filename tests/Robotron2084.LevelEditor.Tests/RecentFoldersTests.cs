using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The recent folders are the last five that were loaded, with the latest first and none there twice.</summary>
public sealed class RecentFoldersTests
{
    [Fact]
    public void TheLastFiveFolders_AreKept_WithTheLatestFirst()
    {
        var recentFolders = RecentFolders.Empty;
        for (var i = 1; i <= 7; i++)
            recentFolders = recentFolders.CreateWithFirst($@"C:\{i}");

        Assert.Equal([@"C:\7", @"C:\6", @"C:\5", @"C:\4", @"C:\3"], recentFolders.FolderPaths);
    }

    [Theory]
    [InlineData(@"C:\one")]
    [InlineData(@"c:\ONE")]
    [InlineData(@"C:\one\")]
    [InlineData(@"C:\\one\\")]
    [InlineData("C:/one")]
    [InlineData(@"C:\two\..\one")]
    public void AFolderThatIsAlreadyThere_MovesToTheTop(string folderPath)
    {
        var recentFolders = new RecentFolders([@"C:\three", @"C:\two", @"C:\one"]).CreateWithFirst(folderPath);

        Assert.Equal(3, recentFolders.FolderPaths.Length);
        Assert.Equal(@"C:\one", recentFolders.FolderPaths[0], true);
        Assert.Equal([@"C:\three", @"C:\two"], recentFolders.FolderPaths[1..]);
    }

    [Fact]
    public void AFolderThatIsTwiceInAFileChangedByHand_IsListedOnce_WhereItWasFirst()
    {
        Assert.Equal([@"C:\one", @"C:\two"], new RecentFolders(["C:/one", @"C:\two", @"C:\ONE\", @"C:\two\..\one", @"C:\Two"]).FolderPaths);
    }

    [Fact]
    public void AnythingThatIsNotAWholePath_IsLeftOut()
    {
        Assert.Equal([@"C:\good", @"\\server\share"], new RecentFolders([null, "", " ", "Waves", "C:\\bad\0", @"C:\good", @"\\server\share"]).FolderPaths);
    }

    [Fact]
    public void TheRootOfADrive_KeepsItsSlash()
    {
        Assert.Equal([@"D:\"], RecentFolders.Empty.CreateWithFirst(@"D:\").FolderPaths);
    }
}
