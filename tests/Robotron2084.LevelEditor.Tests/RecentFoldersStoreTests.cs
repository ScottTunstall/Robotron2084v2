using System.IO;
using Robotron2084.Persistence;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The recent folders are kept in a file that does not have to be there, and that is never written over when it cannot be read.</summary>
public sealed class RecentFoldersStoreTests : IDisposable
{
    private readonly string _filePath;
    private readonly string _folderPath = Path.Combine(Path.GetTempPath(), $"robotron-editor-{Guid.NewGuid():N}");
    private readonly RecentFoldersStore _recentFoldersStore;

    public RecentFoldersStoreTests()
    {
        _filePath = Path.Combine(_folderPath, "LevelEditorSettings.json");
        _recentFoldersStore = new RecentFoldersStore(_filePath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folderPath))
            Directory.Delete(_folderPath, true);
    }

    [Fact]
    public void WithNoFile_ThereAreNoRecentFolders_AndNoneIsMade()
    {
        Assert.Empty(_recentFoldersStore.Load().FolderPaths);
        Assert.False(File.Exists(_filePath));
    }

    [Fact]
    public void WhatIsSaved_IsLoadedAgain_InTheSameOrder()
    {
        _recentFoldersStore.Save(new RecentFolders([@"C:\Göteborg\my_waves", @"C:\two"]));

        Assert.Equal([@"C:\Göteborg\my_waves", @"C:\two"], _recentFoldersStore.Load().FolderPaths);
        Assert.Equal([_filePath], Directory.GetFiles(_folderPath));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{ "RecentFolders": null }""")]
    [InlineData("""{ "RecentFolders": [] }""")]
    public void AFileWithNoFoldersInIt_IsAnEmptyList(string text)
    {
        WriteFile(text);

        Assert.Empty(_recentFoldersStore.Load().FolderPaths);
    }

    [Theory]
    [InlineData("")]
    [InlineData("rubbish")]
    [InlineData("""{ "RecentFolders": "C:\\one" }""")]
    public void ADamagedFile_IsSaidToBe(string text)
    {
        WriteFile(text);

        Assert.Contains(_filePath, Assert.Throws<PersistenceException>(_recentFoldersStore.Load).Message);
        Assert.Equal(text, File.ReadAllText(_filePath));
    }

    [Fact]
    public void ALockedFile_IsSaidToBe()
    {
        WriteFile("{}");

        using (new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.Contains(_filePath, Assert.Throws<PersistenceException>(_recentFoldersStore.Load).Message);
    }

    private void WriteFile(string text)
    {
        Directory.CreateDirectory(_folderPath);
        File.WriteAllText(_filePath, text);
    }
}
