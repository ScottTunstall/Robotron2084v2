using System.Collections.Immutable;
using System.Text;
using Robotron2084.Persistence;
using Robotron2084.Persistence.Models;
using Xunit;

namespace Robotron2084.Tests.Persistence;

/// <summary>Files that belong together are all saved or are all left as they were, and nothing is left beside them.</summary>
public sealed class AtomicFileSetTests : IDisposable
{
    private readonly string _folderPath = Path.Combine(Path.GetTempPath(), $"robotron-file-set-{Guid.NewGuid():N}");
    private readonly string[] _paths;

    public AtomicFileSetTests()
    {
        Directory.CreateDirectory(_folderPath);
        _paths = [.. Enumerable.Range(1, 3).Select(i => Path.Combine(_folderPath, $"{i}.json"))];
        foreach (var path in _paths)
            File.WriteAllText(path, "old");
    }

    public void Dispose()
    {
        Directory.Delete(_folderPath, true);
    }

    [Fact]
    public void EveryFileIsWritten_AndNothingIsLeftBesideThem()
    {
        AtomicFileSet.WriteAll(CreateNewContents());

        AssertFolderHolds("new", "new", "new");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AFileThatCannotBeReplaced_LeavesEveryFileAsItWas(int lockedIndex)
    {
        PersistenceException exception;
        using (LockAgainstReplacing(_paths[lockedIndex]))
            exception = Assert.Throws<PersistenceException>(() => AtomicFileSet.WriteAll(CreateNewContents()));

        Assert.Contains(_paths[lockedIndex], exception.Message);
        Assert.Contains("every file is as it was", exception.Message);
        AssertFolderHolds("old", "old", "old");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AFileThatCannotBeWrittenAtAll_LeavesEveryFileAsItWas(int blockedIndex)
    {
        // A folder in the way of the new contents stops them being written.
        var blockingPath = _paths[blockedIndex] + ".tmp";
        Directory.CreateDirectory(blockingPath);

        Assert.Throws<PersistenceException>(() => AtomicFileSet.WriteAll(CreateNewContents()));

        Directory.Delete(blockingPath);
        AssertFolderHolds("old", "old", "old");
    }

    [Fact]
    public void AFileThatWasNotThereBefore_IsTakenAwayAgain_WhenALaterOneCannotBeReplaced()
    {
        File.Delete(_paths[0]);

        using (LockAgainstReplacing(_paths[2]))
            Assert.Throws<PersistenceException>(() => AtomicFileSet.WriteAll(CreateNewContents()));

        Assert.False(File.Exists(_paths[0]));
        Assert.Equal(2, Directory.GetFileSystemEntries(_folderPath).Length);
    }

    private FileContent[] CreateNewContents()
    {
        ImmutableArray<byte> bytes = [.. Encoding.UTF8.GetBytes("new")];
        return [.. _paths.Select(path => new FileContent(path, bytes))];
    }

    /// <summary>Opens a file so that others can read it but not replace it.</summary>
    private static FileStream LockAgainstReplacing(string path)
    {
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    private void AssertFolderHolds(params string[] texts)
    {
        Assert.Equal(_paths, Directory.GetFileSystemEntries(_folderPath).Order());
        Assert.Equal(texts, _paths.Select(File.ReadAllText));
    }
}
