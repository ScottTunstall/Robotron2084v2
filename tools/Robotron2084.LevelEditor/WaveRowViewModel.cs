using System.Collections.Immutable;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One wave on the screen: a row of the grid.</summary>
public sealed class WaveRowViewModel
{
    /// <summary>Makes the row for a wave.</summary>
    /// <param name="waveTableRow">The wave.</param>
    public WaveRowViewModel(WaveTableRow waveTableRow)
    {
        WaveNumber = waveTableRow.WaveNumber;
        Cells = [.. WaveParameter.All.Select(waveParameter => CreateCell(waveParameter, waveTableRow))];
        MarkCells();
        foreach (var cell in Cells)
            cell.PropertyChanged += (_, _) => MarkCells();
    }

    /// <summary>The wave's number.</summary>
    public int WaveNumber { get; }

    /// <summary>The wave's values, in the order of <see cref="WaveParameter.All" />.</summary>
    public ImmutableArray<WaveCellViewModel> Cells { get; }

    /// <summary>Gets the wave as it now is.</summary>
    /// <returns>The wave, or null when something that has been typed is not a value.</returns>
    public WaveTableRow? GetWaveTableRow()
    {
        var values = Cells.Select(cell => cell.GetValue()).ToArray();
        return values.Contains(null) ? null : WaveParameter.CreateRow(values);
    }

    /// <summary>Gets everything that is wrong with the wave.</summary>
    /// <returns>A sentence for each problem, or nothing when the wave can be saved.</returns>
    public IReadOnlyList<string> GetProblems()
    {
        var cellProblems = Cells.Select(cell => cell.GetProblem()).OfType<string>().ToArray();
        if (cellProblems.Length > 0)
            return cellProblems;

        return [.. GetWaveProblems().Select(problem => problem.Message)];
    }

    /// <summary>Marks each value that is part of something wrong with the wave as a whole, and takes the mark off the others.</summary>
    private void MarkCells()
    {
        var waveProblems = GetWaveProblems();
        foreach (var cell in Cells)
            cell.SetWaveProblems([.. waveProblems.Where(problem => problem.ParameterNames.Contains(cell.Name)).Select(problem => problem.Message)]);
    }

    /// <summary>Gets what the game finds wrong with the wave, or nothing while something that has been typed is not a value.</summary>
    private IReadOnlyList<WaveProblem> GetWaveProblems()
    {
        return GetWaveTableRow()?.GetProblems() ?? [];
    }

    private static WaveCellViewModel CreateCell(WaveParameter waveParameter, WaveTableRow waveTableRow)
    {
        WaveLimit? waveLimit = null;
        if (waveParameter.ValueType == typeof(int))
            waveLimit = WaveLimits.Get(waveParameter.Name);

        return new WaveCellViewModel(waveParameter.Name, waveParameter.ValueType, waveParameter.GetText(waveTableRow), waveLimit);
    }
}
