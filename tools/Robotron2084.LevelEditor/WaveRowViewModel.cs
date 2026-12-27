using System.Collections.Immutable;
using System.ComponentModel;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One wave on the screen: a row of the grid.</summary>
public sealed class WaveRowViewModel
{
    private readonly WaveRowType _waveRowType;

    /// <summary>Whether several values are being changed that count as one change.</summary>
    private bool _isChangingTogether;

    /// <summary>Makes the row for a wave.</summary>
    /// <param name="waveRowType">What kind of wave it is.</param>
    /// <param name="waveNumber">The wave's number.</param>
    /// <param name="wave">The wave.</param>
    public WaveRowViewModel(WaveRowType waveRowType, int waveNumber, object wave)
        : this(waveRowType, waveNumber, [.. waveRowType.Parameters.Select(waveParameter => waveRowType.GetText(wave, waveParameter.Name))])
    {
    }

    private WaveRowViewModel(WaveRowType waveRowType, int waveNumber, ImmutableArray<string> texts)
    {
        _waveRowType = waveRowType;
        WaveNumber = waveNumber;
        Cells = [.. waveRowType.Parameters.Zip(texts, CreateCell)];
        foreach (var waveParameterSwitch in waveRowType.Switches)
            FollowSwitch(waveParameterSwitch);

        MarkCells();
        foreach (var cell in Cells)
            cell.PropertyChanged += OnCellChanged;
    }

    /// <summary>Raised when values have been changed: once for a change to several of them.</summary>
    /// <remarks>A switch and the value it puts back to its value for off have both changed by the first time it is raised.</remarks>
    public event EventHandler? Changed;

    /// <summary>The wave's number.</summary>
    public int WaveNumber { get; }

    /// <summary>The wave's values, in the order of <see cref="WaveRowType.Parameters" />.</summary>
    public ImmutableArray<WaveCellViewModel> Cells { get; }

    /// <summary>One of the wave's values.</summary>
    /// <param name="parameterName">The value's name in the file.</param>
    public WaveCellViewModel this[string parameterName] => Cells.Single(cell => cell.Name == parameterName);

    /// <summary>Makes a copy of the row, mistakes and all, that can be changed without changing this one.</summary>
    public WaveRowViewModel CreateCopy()
    {
        return new WaveRowViewModel(_waveRowType, WaveNumber, GetTexts());
    }

    /// <summary>Gets the wave as it now is.</summary>
    /// <returns>The wave, or null when something that has been typed is not a value.</returns>
    public object? GetWave()
    {
        var values = Cells.Select(cell => cell.GetValue()).ToArray();
        return values.Contains(null) ? null : _waveRowType.CreateWave(values);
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

    /// <summary>Gets every value as it is on the screen, in the order of <see cref="Cells" />.</summary>
    public ImmutableArray<string> GetTexts()
    {
        return [.. Cells.Select(cell => cell.Text)];
    }

    /// <summary>Changes every value to another wave's, except the wave's number.</summary>
    /// <param name="texts">The other wave's values, in the order of <see cref="Cells" />.</param>
    public void SetTexts(ImmutableArray<string> texts)
    {
        ChangeTogether(() => ReplaceTexts(texts));
    }

    /// <summary>Changes every value to a copied wave's, except the wave's number. A value whose switch is off goes to its value for off.</summary>
    /// <param name="texts">The copied wave's values, in the order of <see cref="Cells" />.</param>
    public void Paste(ImmutableArray<string> texts)
    {
        ChangeTogether(() =>
        {
            ReplaceTexts(texts);
            foreach (var waveParameterSwitch in _waveRowType.Switches)
                ApplySwitch(waveParameterSwitch);
        });
    }

    private void ReplaceTexts(ImmutableArray<string> texts)
    {
        foreach (var (cell, text) in Cells.Zip(texts))
        {
            if (cell.Name != nameof(WaveNumber))
                cell.Text = text;
        }
    }

    /// <summary>Makes several changes, and looks at the wave again only once, after the last.</summary>
    /// <param name="change">Makes the changes.</param>
    private void ChangeTogether(Action change)
    {
        _isChangingTogether = true;
        try
        {
            change();
        }
        finally
        {
            _isChangingTogether = false;
            FinishChange();
        }
    }

    /// <summary>Follows a value that was changed. Whether it can be changed is not part of the wave.</summary>
    private void OnCellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WaveCellViewModel.Text) && !_isChangingTogether)
            FinishChange();
    }

    private void FinishChange()
    {
        MarkCells();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lets a value be changed only while its switch is on, and puts it back to its value for off when the switch goes off.</summary>
    /// <param name="waveParameterSwitch">The switch, and the value it allows.</param>
    private void FollowSwitch(WaveParameterSwitch waveParameterSwitch)
    {
        var switchCell = this[waveParameterSwitch.SwitchName];
        this[waveParameterSwitch.ParameterName].IsEnabled = switchCell.Checked;
        switchCell.PropertyChanged += (_, _) => ApplySwitch(waveParameterSwitch);
    }

    private void ApplySwitch(WaveParameterSwitch waveParameterSwitch)
    {
        var cell = this[waveParameterSwitch.ParameterName];
        cell.IsEnabled = this[waveParameterSwitch.SwitchName].Checked;
        if (!cell.IsEnabled)
            cell.Text = waveParameterSwitch.TextWhenOff;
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
        if (GetWave() is { } wave)
            return _waveRowType.GetProblems(wave);

        return [];
    }

    private static WaveCellViewModel CreateCell(WaveParameter waveParameter, string text)
    {
        return new WaveCellViewModel(waveParameter, text);
    }
}
