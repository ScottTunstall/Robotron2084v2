using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Robotron2084.LevelEditor;

/// <summary>One wave table: a grid with a row for each wave and a column for each thing it says, and how many waves repeat above it.</summary>
public partial class WaveTableView : UserControl
{
    private readonly Func<WaveRowViewModel, IWaveDialog> _createWaveDialog;
    private readonly IWaveRowClipboard _waveRowClipboard;
    private readonly WaveRowMenu _waveRowMenu = new();
    private readonly WaveTableViewModel _waveTableViewModel;
    private readonly WaveValueMenu _waveValueMenu = new();

    /// <summary>Makes the view.</summary>
    /// <param name="waveTableViewModel">The table to show.</param>
    /// <param name="waveRowClipboard">Where copied waves are kept.</param>
    /// <param name="createWaveDialog">Makes the dialog for one of the table's waves.</param>
    public WaveTableView(WaveTableViewModel waveTableViewModel, IWaveRowClipboard waveRowClipboard, Func<WaveRowViewModel, IWaveDialog> createWaveDialog)
    {
        _createWaveDialog = createWaveDialog;
        _waveTableViewModel = waveTableViewModel;
        _waveRowClipboard = waveRowClipboard;
        InitializeComponent();

        _waveRowMenu.Opened += PrepareRowMenu;
        _waveRowMenu.EditItem.Click += (_, _) => EditWave(_waveRowMenu.GetRow());
        _waveRowMenu.CopyItem.Click += CopyRows;
        _waveRowMenu.PasteItem.Click += PasteRows;
        WaveGrid.RowHeaderStyle = CreateRowHeaderStyle();
        _waveValueMenu.Opened += PrepareValueMenu;
        _waveValueMenu.CopyItem.Click += CopyValue;
        _waveValueMenu.PasteItem.Click += PasteValue;

        var waveGridColumnFactory = new WaveGridColumnFactory(this);
        for (var i = 0; i < waveTableViewModel.Parameters.Length; i++)
        {
            var column = waveGridColumnFactory.Create(waveTableViewModel.Parameters[i], i);
            column.CellStyle.Setters.Add(new Setter(ContextMenuProperty, _waveValueMenu));
            WaveGrid.Columns.Add(column);
        }

        DataContext = waveTableViewModel;
        waveTableViewModel.RepeatedCount.PropertyChanged += (_, _) => ShowRepeatNote();
        ShowRepeatNote();
    }

    /// <summary>Whether a cell is being edited. What is in it is not part of the wave until it is finished.</summary>
    public bool IsCellBeingEdited => GetCurrentCellContent()?.Parent is DataGridCell { IsEditing: true };

    /// <summary>Takes what is being typed, so that it is not left out. Whatever is typed next is another change.</summary>
    public void FinishEditing()
    {
        WaveGrid.CommitEdit(DataGridEditingUnit.Row, true);
        _waveTableViewModel.FinishTyping();
    }

    /// <summary>Scrolls to a value, selects it, and moves the keyboard to it.</summary>
    /// <param name="waveRowViewModel">The wave.</param>
    /// <param name="parameterName">The value's name in the file.</param>
    public void ShowCell(WaveRowViewModel waveRowViewModel, string parameterName)
    {
        var columnIndex = _waveTableViewModel.Parameters.Select(waveParameter => waveParameter.Name).ToList().IndexOf(parameterName);
        var column = WaveGrid.Columns[columnIndex];

        // A tab that has only just been picked has no cells until it is laid out.
        UpdateLayout();
        WaveGrid.ScrollIntoView(waveRowViewModel, column);
        SelectCell(new DataGridCellInfo(waveRowViewModel, column));
    }

    private void SelectCell(DataGridCellInfo cell)
    {
        WaveGrid.UnselectAllCells();
        WaveGrid.Focus();
        WaveGrid.CurrentCell = cell;
        WaveGrid.SelectedCells.Add(cell);
    }

    private void FinishTyping(object sender, KeyboardFocusChangedEventArgs e)
    {
        _waveTableViewModel.FinishTyping();
    }

    private void ShowRepeatNote()
    {
        RepeatNote.Text = _waveTableViewModel.GetRepeatNote();
    }

    /// <summary>Makes the style of the blank first column, which has the menu.</summary>
    private Style CreateRowHeaderStyle()
    {
        var style = new Style(typeof(DataGridRowHeader), (Style)FindResource("RowHeaderStyle"));
        style.Setters.Add(new Setter(ContextMenuProperty, _waveRowMenu));
        style.Setters.Add(new EventSetter(PreviewMouseDoubleClickEvent, new MouseButtonEventHandler(OnRowHeaderDoubleClick)));
        return style;
    }

    /// <summary>Stops a cell that is switched off being edited from the keyboard.</summary>
    private void OnBeginningEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        var content = e.Column.GetCellContent(e.Row);
        e.Cancel = content is { IsEnabled: false };
    }

    /// <summary>Moves the keyboard to a check box as its cell starts to be edited, so that the space bar changes it. The grid does it for the other cells.</summary>
    private void OnPreparingCellForEdit(object? sender, DataGridPreparingCellForEditEventArgs e)
    {
        if (e.EditingElement is ContentPresenter)
            e.EditingElement.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    /// <summary>Does what F2 and Enter do. F2 is for the first selected wave while rows are selected, and otherwise for the cell, which the grid sees to.</summary>
    private void EditOnKey(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None || IsCellBeingEdited)
            return;

        if (e.Key == Key.Enter)
        {
            e.Handled = EditCell();
        }
        else if (e.Key == Key.F2 && AreRowsSelected())
        {
            e.Handled = true;
            EditWave(GetSelectedRows()[0]);
        }
    }

    /// <summary>Starts to edit the current cell, if it can be edited, and shows the choices if it has a list of them.</summary>
    /// <returns>False when it cannot be edited. The key is then left to the grid, which moves to the cell below.</returns>
    private bool EditCell()
    {
        if (!WaveGrid.BeginEdit())
            return false;

        if (GetCurrentCellContent() is ComboBox comboBox)
            comboBox.IsDropDownOpen = true;

        return true;
    }

    private void OnRowHeaderDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;

        e.Handled = true;
        EditWave((WaveRowViewModel)((DataGridRowHeader)sender).DataContext);
    }

    /// <summary>Opens a wave's dialog on its first tab.</summary>
    /// <param name="waveRowViewModel">The wave.</param>
    private void EditWave(WaveRowViewModel waveRowViewModel)
    {
        FinishEditing();
        OpenDialog(waveRowViewModel, nameof(WaveRowViewModel.WaveNumber));
    }

    /// <summary>Gets what is in the current cell: the control that edits it while it is being edited, and otherwise the one that shows it.</summary>
    private FrameworkElement? GetCurrentCellContent()
    {
        return WaveGrid.CurrentColumn?.GetCellContent(WaveGrid.CurrentItem);
    }

    /// <summary>Opens the wave's dialog, unless the value is one that the dialog does not have. That one is changed in the grid.</summary>
    /// <remarks>It leaves a check box alone, because the first of the two clicks has already changed it, and the second changes it back.</remarks>
    private void OnCellDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (IsInCheckBox(e.OriginalSource as Visual))
            return;

        FinishEditing();
        var cell = (DataGridCell)sender;
        var parameterName = _waveTableViewModel.Parameters[WaveGrid.Columns.IndexOf(cell.Column)].Name;
        e.Handled = OpenDialog((WaveRowViewModel)cell.DataContext, parameterName);
    }

    private static bool IsInCheckBox(Visual? visual)
    {
        while (visual is not (null or CheckBox or DataGridCell))
            visual = VisualTreeHelper.GetParent(visual) as Visual;

        return visual is CheckBox;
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

    /// <summary>Shows which waves the menu is for, and whether the copied ones can be pasted over them.</summary>
    /// <remarks>It is for all the selected waves when it is opened on one of them, and otherwise only for the one it is opened on.</remarks>
    private void PrepareRowMenu(object sender, RoutedEventArgs e)
    {
        FinishEditing();
        var waveRowViewModel = _waveRowMenu.GetRow();
        if (!WaveGrid.SelectedItems.Contains(waveRowViewModel))
            SelectRows([waveRowViewModel]);

        _waveRowMenu.SetPasteProblem(_waveTableViewModel.GetPasteProblem(_waveRowClipboard.GetRows(), GetSelectedRows()));
    }

    /// <summary>Selects the cell the menu is opened on, unless it is one of several that are, and shows what can be done with them.</summary>
    private void PrepareValueMenu(object sender, RoutedEventArgs e)
    {
        FinishEditing();
        var gridCell = _waveValueMenu.GetCell();
        if (!gridCell.IsSelected || AreRowsSelected())
            SelectCell(new DataGridCellInfo(gridCell));

        _waveValueMenu.CopyItem.IsEnabled = WaveGrid.SelectedCells.Count == 1;
        _waveValueMenu.SetPasteProblem(_waveTableViewModel.GetPasteProblem(_waveRowClipboard.GetValue(), GetSelectedValues()));
    }

    /// <summary>Finds whether there are rows or one value to copy. The grid copies several values by itself, for a spreadsheet, and a cell being edited copies its own text.</summary>
    private void FindWhetherCopyIsPossible(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = AreRowsSelected() || (WaveGrid.SelectedCells.Count == 1 && !IsCellBeingEdited);
    }

    private void FindWhetherPasteIsPossible(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = AreRowsSelected() || (WaveGrid.SelectedCells.Count > 0 && !IsCellBeingEdited);
    }

    private void CopySelection(object sender, RoutedEventArgs e)
    {
        if (AreRowsSelected())
            CopyRows(sender, e);
        else
            CopyValue(sender, e);
    }

    private void PasteOverSelection(object sender, RoutedEventArgs e)
    {
        if (AreRowsSelected())
            PasteRows(sender, e);
        else
            PasteValue(sender, e);
    }

    private bool AreRowsSelected()
    {
        return WaveGrid.SelectedItems.Count > 0;
    }

    private void CopyRows(object sender, RoutedEventArgs e)
    {
        FinishEditing();
        var copiedWaveRows = _waveTableViewModel.CreateCopy(GetSelectedRows());
        Copy(() => _waveRowClipboard.SetRows(copiedWaveRows));
    }

    private void CopyValue(object sender, RoutedEventArgs e)
    {
        var copiedWaveValue = _waveTableViewModel.CreateCopy(GetSelectedValues().Single());
        Copy(() => _waveRowClipboard.SetValue(copiedWaveValue));
    }

    /// <summary>Puts something on the clipboard, or says why it cannot.</summary>
    /// <param name="setClipboard">Puts it there.</param>
    private void Copy(Action setClipboard)
    {
        try
        {
            setClipboard();
        }
        catch (ExternalException)
        {
            ShowError("Nothing was copied, because another program is using the clipboard. Try again.");
        }
    }

    /// <summary>Pastes the copied waves and selects the ones that were changed, or says why they cannot be pasted.</summary>
    private void PasteRows(object sender, RoutedEventArgs e)
    {
        FinishEditing();
        var copiedWaveRows = _waveRowClipboard.GetRows();
        var selectedRows = GetSelectedRows();
        if (_waveTableViewModel.GetPasteProblem(copiedWaveRows, selectedRows) is { } problem)
        {
            ShowError(problem);
            return;
        }

        SelectRows(_waveTableViewModel.Paste(copiedWaveRows!, selectedRows));
    }

    /// <summary>Pastes the copied value over every selected one, or says why it cannot be pasted.</summary>
    private void PasteValue(object sender, RoutedEventArgs e)
    {
        var copiedWaveValue = _waveRowClipboard.GetValue();
        var cells = GetSelectedValues();
        if (_waveTableViewModel.GetPasteProblem(copiedWaveValue, cells) is { } problem)
        {
            ShowError(problem);
            return;
        }

        _waveTableViewModel.Paste(copiedWaveValue!, cells);
    }

    private ImmutableArray<WaveCellViewModel> GetSelectedValues()
    {
        return [.. WaveGrid.SelectedCells.Select(cell => ((WaveRowViewModel)cell.Item).Cells[WaveGrid.Columns.IndexOf(cell.Column)])];
    }

    /// <summary>Gets the waves that are selected, in the order of the table. The grid has them in the order they were clicked.</summary>
    private ImmutableArray<WaveRowViewModel> GetSelectedRows()
    {
        return [.. WaveGrid.SelectedItems.Cast<WaveRowViewModel>().OrderBy(waveRowViewModel => waveRowViewModel.WaveNumber)];
    }

    private void SelectRows(ImmutableArray<WaveRowViewModel> waveRowViewModels)
    {
        WaveGrid.UnselectAllCells();
        foreach (var waveRowViewModel in waveRowViewModels)
            WaveGrid.SelectedItems.Add(waveRowViewModel);
    }

    private void ShowError(string message)
    {
        var window = Window.GetWindow(this)!;
        MessageBox.Show(window, message, window.Title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
