using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Everything in a wave has a name and a description in plain words, and nothing from the code or the files.</summary>
public sealed class WaveTextsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void EverythingInAWave_HasANameAndADescription(int tableIndex)
    {
        var waveParameters = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables[tableIndex].Parameters;

        Assert.All(waveParameters, waveParameter => Assert.EndsWith(".", waveParameter.Text.Description));
        Assert.Distinct(waveParameters.Select(waveParameter => waveParameter.Text.Label));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void NoNameOrDescription_UsesTheWordsOfTheCode(int tableIndex)
    {
        string[] wordsOfTheCode = ["beat", "frame", "interval", "arcade", "floor", "reserve", "opening", "fiftieth", "parameter"];
        var waveParameters = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables[tableIndex].Parameters;

        Assert.All(waveParameters, waveParameter => Assert.DoesNotContain(wordsOfTheCode,
            word => $"{waveParameter.Text.Label} {waveParameter.Text.Description}".Contains(word, StringComparison.OrdinalIgnoreCase)));
    }
}
