using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Robotron2084.LevelEditor;

/// <summary>One wave table: a grid with a row for each wave and a column for each thing it says, and how many waves repeat above it.</summary>
public partial class WaveTableView : UserControl
{
    private readonly Func<WaveRowViewModel, IWaveDialog> _createWaveDialog;
    private readonly IWaveRowClipboard _waveRowClipboard;
    private readonly WaveRowMenu _waveRowMenu = new();
    private readonly WaveTableViewModel _waveTableViewModel;

    /// <summary>Makes the view.</summary>
    /// <param name="waveTableViewModel">The table to show.</param>
    /// <param name="waveRowClipboard">Where a copied wave is kept.</param>
    /// <param name="createWaveDialog">Makes the dialog for one of the table's waves.</param>
    public WaveTableView(WaveTableViewModel waveTableViewModel, IWaveRowClipboard waveRowClipboard, Func<WaveRowViewModel, IWaveDialog> createWaveDialog)
    {
        _createWaveDialog = createWaveDialog;
        _waveTableViewModel = waveTableViewModel;
        _waveRowClipboard = waveRowClipboard;
        InitializeComponent();

        _waveRowMenu.Opened += PrepareRowMenu;
        _waveRowMenu.CopyItem.Click += CopyRow;
        _waveRowMenu.PasteItem.Click += PasteRow;

        var waveGridColumnFactory = new WaveGridColumnFactory(this, _waveRowMenu);
        for (var i = 0; i < waveTableViewModel.Parameters.Length; i++)
            WaveGrid.Columns.Add(waveGridColumnFactory.Create(waveTableViewModel.Parameters[i], i));

        DataContext = waveTableViewModel;
    }

    /// <summary>Takes what is in the cell being typed in, so that it is not left out.</summary>
    public void FinishEditing()
    {
        WaveGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    /// <summary>Stops a cell that is switched off being edited from the keyboard.</summary>
    private void OnBeginningEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        var content = e.Column.GetCellContent(e.Row);
        e.Cancel = content is { IsEnabled: false };
    }

    /// <summary>Opens the wave's dialog, unless the value is one that the dialog does not have. That one is changed in the grid.</summary>
    private void OnCellDoubleClick(object sender, MouseButtonEventArgs e)
    {
        FinishEditing();
        var cell = (DataGridCell)sender;
        var parameterName = _waveTableViewModel.Parameters[WaveGrid.Columns.IndexOf(cell.Column)].Name;
        e.Handled = OpenDialog((WaveRowViewModel)cell.DataContext, parameterName);
    }

    /// <summary>Shows a wave's dialog and waits for it to be closed.</summary>
    /// <param name="waveRowViewModel">The wave.</param>
    /// <param name="parameterName">The name of the value to start on. The wave's number stands for the whole wave.</param>
    /// <returns>False when the dialog does not have the value, so it was not shown.</returns>
    private bool OpenDialog(WaveRowViewModel waveRowViewModel, string parameterName)
    {
        var waveDialog = _createWaveDialog(waveRowViewModel);
        var hasValue = waveDialog.HasValue(parameterName);
        if (!hasValue && parameterName != nameof(WaveRowViewModel.WaveNumber))
        {
            waveDialog.Close();
            return false;
        }

        if (hasValue)
            waveDialog.SelectValue(parameterName);

        waveDialog.Owner = Window.GetWindow(this)!;
        waveDialog.ShowDialog();
        return true;
    }

    /// <summary>Shows which wave the menu is for, and whether there is a wave that can be pasted over it.</summary>
    private void PrepareRowMenu(object sender, RoutedEventArgs e)
    {
        FinishEditing();
        SelectRow(_waveRowMenu.GetRow());
        _waveRowMenu.PasteItem.IsEnabled = GetRowToPaste() is not null;
    }

    private void CopyRow(object sender, RoutedEventArgs e)
    {
        var copiedWaveRow = _waveTableViewModel.CreateCopy(_waveRowMenu.GetRow());
        try
        {
            _waveRowClipboard.SetRow(copiedWaveRow);
        }
        catch (ExternalException)
        {
            ShowError("The row was not copied, because another program is using the clipboard. Try again.");
        }
    }

    private void PasteRow(object sender, RoutedEventArgs e)
    {
        if (GetRowToPaste() is { } copiedWaveRow)
            _waveTableViewModel.Paste(copiedWaveRow, _waveRowMenu.GetRow());
    }

    private void SelectRow(WaveRowViewModel waveRowViewModel)
    {
        WaveGrid.SelectedCells.Clear();
        foreach (var column in WaveGrid.Columns)
            WaveGrid.SelectedCells.Add(new DataGridCellInfo(waveRowViewModel, column));
    }

    /// <summary>Gets the copied wave.</summary>
    /// <returns>The wave, or null when there is none, or it is from another table.</returns>
    private CopiedWaveRow? GetRowToPaste()
    {
        var copiedWaveRow = _waveRowClipboard.GetRow();
        if (copiedWaveRow is null || !_waveTableViewModel.IsFromThisTable(copiedWaveRow))
            return null;

        return copiedWaveRow;
    }

    private void ShowError(string message)
    {
        var window = Window.GetWindow(this)!;
        MessageBox.Show(window, message, window.Title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
