using Robotron2084.Persistence;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>The wave table files that cannot be loaded are found, and can be put back as they came with the game.</summary>
public sealed class WaveTableFolderTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"robotron-wave-folder-{Guid.NewGuid():N}");

    private readonly WaveTableFolder _waveTableFolder;

    public WaveTableFolderTests()
    {
        Directory.CreateDirectory(_path);
        foreach (var fileName in WaveTableFileNames.All)
            File.Copy(GetShippedPath(fileName), GetPath(fileName));

        _waveTableFolder = new WaveTableFolder(_path);
    }

    public void Dispose()
    {
        Directory.Delete(_path, true);
    }

    [Fact]
    public void TheFilesTheGameComesWith_HaveNoFaults()
    {
        Assert.Empty(WaveTableFolder.Default.GetFaults());
        Assert.Empty(_waveTableFolder.GetFaults());
    }

    [Fact]
    public void Revert_WritesEveryFileFromTheTablesInTheCode()
    {
        Directory.Delete(_path, true);

        _waveTableFolder.Revert(_waveTableFolder.GetFaults());

        Assert.Equal(ClassicWaveTableDefaults.Table.Waves, _waveTableFolder.LoadClassic().Waves);
        Assert.Equal(ClassicWaveTableDefaults.Table.RepeatedCount, _waveTableFolder.LoadClassic().RepeatedCount);
        AssertHolds(ExtendedWaveTableDefaults.Table, WaveTableFileNames.Extended);
        AssertHolds(TwoPlayerSimultaneousExtendedWaveTableDefaults.Table, WaveTableFileNames.TwoPlayerSimultaneousExtended);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a table")]
    [InlineData("null")]
    [InlineData("{ \"RepeatedCount\": 1, \"Waves\": [] }")]
    public void AFileThatCannotBeLoaded_IsTheOnlyFault_AndIsPutBack(string text)
    {
        File.WriteAllText(GetPath(WaveTableFileNames.Extended), text);

        var waveTableFault = Assert.Single(_waveTableFolder.GetFaults());
        _waveTableFolder.Revert([waveTableFault]);

        Assert.Equal(WaveTableFileNames.Extended, waveTableFault.FileName);
        Assert.Contains(GetPath(WaveTableFileNames.Extended), waveTableFault.Message);
        Assert.Empty(_waveTableFolder.GetFaults());
    }

    [Fact]
    public void Revert_LeavesTheChangesInTheOtherFiles()
    {
        var changedText = File.ReadAllText(GetPath(WaveTableFileNames.Classic)).Replace("\"GruntCount\": 15", "\"GruntCount\": 16");
        File.WriteAllText(GetPath(WaveTableFileNames.Classic), changedText);
        File.Delete(GetPath(WaveTableFileNames.Extended));

        _waveTableFolder.Revert(_waveTableFolder.GetFaults());

        Assert.Equal(changedText, File.ReadAllText(GetPath(WaveTableFileNames.Classic)));
        Assert.Equal(16, _waveTableFolder.LoadClassic().GetParameters(1).GruntCount);
    }

    [Fact]
    public void AFileThatCannotBeWritten_IsReported()
    {
        File.Delete(GetPath(WaveTableFileNames.Extended));
        Directory.CreateDirectory(GetPath(WaveTableFileNames.Extended));
        var waveTableFaults = _waveTableFolder.GetFaults();

        var exception = Assert.Throws<PersistenceException>(() => _waveTableFolder.Revert(waveTableFaults));

        Assert.Contains(GetPath(WaveTableFileNames.Extended), exception.Message);
    }

    /// <summary>Checks that a file holds an EXTENDED table: every wave, and how many of them repeat.</summary>
    /// <param name="expected">The table.</param>
    /// <param name="fileName">The file's name.</param>
    private void AssertHolds(ExtendedWaves expected, string fileName)
    {
        var waveTable = _waveTableFolder.LoadExtended(fileName);

        Assert.Equal(expected.Waves, waveTable.Waves);
        Assert.Equal(expected.RepeatedCount, waveTable.RepeatedCount);
    }

    private static string GetShippedPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Content", "Waves", fileName);
    }

    private string GetPath(string fileName)
    {
        return Path.Combine(_path, fileName);
    }
}
