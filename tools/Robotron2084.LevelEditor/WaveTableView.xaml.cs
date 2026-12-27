using System.Windows.Controls;

namespace Robotron2084.LevelEditor;

/// <summary>One wave table: a grid with a row for each wave and a column for each thing it says, and the table's own numbers above it.</summary>
public partial class WaveTableView : UserControl
{
    /// <summary>Makes the view.</summary>
    /// <param name="waveTableViewModel">The table to show.</param>
    public WaveTableView(WaveTableViewModel waveTableViewModel)
    {
        InitializeComponent();

        var waveGridColumnFactory = new WaveGridColumnFactory(this);
        for (var i = 0; i < WaveParameter.All.Length; i++)
            WaveGrid.Columns.Add(waveGridColumnFactory.Create(WaveParameter.All[i], i));

        DataContext = waveTableViewModel;
    }

    /// <summary>Takes what is in the cell being typed in, so that it is not left out.</summary>
    public void FinishEditing()
    {
        WaveGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }
}
