using System.Windows;
using System.Windows.Controls;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>One wave table: a grid with a row for each wave and a column for each thing its file has, and the table's own numbers above it.</summary>
public partial class WaveTableView : UserControl
{
    /// <summary>Makes the view.</summary>
    /// <param name="waveTableViewModel">The table to show.</param>
    public WaveTableView(WaveTableViewModel waveTableViewModel)
    {
        InitializeComponent();

        var waveGridColumnFactory = new WaveGridColumnFactory(this);
        for (var i = 0; i < WaveParameter.All.Length; i++)
            if (waveTableViewModel.Format.Has(WaveParameter.All[i].Name))
                WaveGrid.Columns.Add(waveGridColumnFactory.Create(WaveParameter.All[i], i));

        if (!waveTableViewModel.Format.Has(nameof(WaveTable.WholeFamilyRescuesForBonusWave)))
            RescuesPanel.Visibility = Visibility.Collapsed;

        DataContext = waveTableViewModel;
    }

    /// <summary>Takes what is in the cell being typed in, so that it is not left out.</summary>
    public void FinishEditing()
    {
        WaveGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }
}
