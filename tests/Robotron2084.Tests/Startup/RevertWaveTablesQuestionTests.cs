using Robotron2084.Startup;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Startup;

/// <summary>The question about wave tables that cannot be loaded says what is wrong, and what YES and NO do.</summary>
public sealed class RevertWaveTablesQuestionTests
{
    [Fact]
    public void OneFile_IsNamedWithItsFault()
    {
        var question = RevertWaveTablesQuestion.GetText([new WaveTableFault("a.json", "a.json is damaged.")]);

        Assert.StartsWith("a.json is damaged.", question);
        Assert.Contains("revert this file", question);
    }

    [Fact]
    public void SeveralFiles_AreAllInOneQuestion()
    {
        var question = RevertWaveTablesQuestion.GetText([new WaveTableFault("a.json", "a.json is damaged."), new WaveTableFault("b.json", "b.json is missing.")]);

        Assert.Contains("a.json is damaged.", question);
        Assert.Contains("b.json is missing.", question);
        Assert.Contains("revert these 2 files", question);
    }

    [Fact]
    public void ALongFault_IsCutShort_SoThatTheButtonsStayOnTheScreen()
    {
        var lines = Enumerable.Range(1, RevertWaveTablesQuestion.MostLinesPerFault + 3).Select(number => $"line {number}!");

        var question = RevertWaveTablesQuestion.GetText([new WaveTableFault("a.json", string.Join(Environment.NewLine, lines))]);

        Assert.Contains($"line {RevertWaveTablesQuestion.MostLinesPerFault}!", question);
        Assert.DoesNotContain($"line {RevertWaveTablesQuestion.MostLinesPerFault + 1}!", question);
        Assert.Contains("... and 3 more.", question);
    }
}
