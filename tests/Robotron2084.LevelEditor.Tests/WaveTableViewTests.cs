using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>What is put in a cell of the grid reaches the wave, however the editing ends.</summary>
public sealed class WaveTableViewTests
{
    private const int RowIndex = 2;

    [Theory]
    [InlineData("GruntCount", "77")]
    [InlineData("GruntCount", "lots")]
    [InlineData("MommyCount", "41")]
    [InlineData("ElectrodeType", "Block")]
    public void SavingWhileACellIsBeingEdited_TakesWhatIsInIt(string parameterName, string text)
    {
        RunOnWindowThread(waveTableView =>
        {
            Edit(waveTableView, parameterName, text);

            waveTableView.FinishEditing();

            Assert.Equal(text, GetCell(waveTableView, parameterName).Text);
        });
    }

    [Theory]
    [InlineData("GruntCount", "77")]
    [InlineData("GruntCount", "lots")]
    [InlineData("MommyCount", "41")]
    [InlineData("ElectrodeType", "Block")]
    public void PressingEnterInACell_TakesWhatIsInIt(string parameterName, string text)
    {
        RunOnWindowThread(waveTableView =>
        {
            Edit(waveTableView, parameterName, text);

            Press(waveTableView, Key.Enter);

            Assert.Equal(text, GetCell(waveTableView, parameterName).Text);
        });
    }

    [Theory]
    [InlineData("GruntCount", "77")]
    [InlineData("ElectrodeType", "Block")]
    public void PressingEscapeInACell_PutsBackWhatWasThere(string parameterName, string text)
    {
        RunOnWindowThread(waveTableView =>
        {
            var before = GetCell(waveTableView, parameterName).Text;
            Edit(waveTableView, parameterName, text);

            // Escape is this command's key. A key press would only be Escape while nobody holds SHIFT, CTRL or ALT on the real keyboard.
            DataGrid.CancelEditCommand.Execute(null, waveTableView.WaveGrid.CurrentColumn.GetCellContent(waveTableView.WaveGrid.CurrentItem));
            waveTableView.FinishEditing();

            Assert.Equal(before, GetCell(waveTableView, parameterName).Text);
        });
    }

    [Fact]
    public void EachTable_ShowsItsOwnColumns()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(typeof(ClassicWaveTableRow).GetProperties().Length, waveTableView.WaveGrid.Columns.Count);
            Assert.DoesNotContain("Grunt\nReserve\nCount", GetHeadings(waveTableView));
        }, WaveTableFileNames.Classic);

        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(typeof(ExtendedWaveTableRow).GetProperties().Length, waveTableView.WaveGrid.Columns.Count);
            Assert.Contains("Grunt\nReserve\nCount", GetHeadings(waveTableView));
        });
    }

    [Fact]
    public void AnExtendedTable_ShowsWhatKindOfWaveItIs_NextToItsNumber()
    {
        RunOnWindowThread(waveTableView =>
            Assert.Equal(["Wave\nNumber", "Is\nSpecial\nWave", "Is\nBonus\nWave", "Time\nLimit\nIn\nSeconds", "Grunt\nCount"], GetHeadings(waveTableView).Take(5)));
    }

    [Fact]
    public void TheTimeLimitCell_CanOnlyBeEditedInABonusWave()
    {
        RunOnWindowThread(waveTableView =>
        {
            Select(waveTableView, "TimeLimitInSeconds");
            Assert.False(waveTableView.WaveGrid.BeginEdit());

            GetCell(waveTableView, "IsBonusWave").Checked = true;
            Edit(waveTableView, "TimeLimitInSeconds", "45");
            waveTableView.FinishEditing();

            Assert.Equal("45", GetCell(waveTableView, "TimeLimitInSeconds").Text);
        });
    }

    [Fact]
    public void OnlyTheWaveNumbers_HaveTheMenuForTheRow()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.IsType<WaveRowMenu>(GetGridCell(waveTableView, "WaveNumber", RowIndex).ContextMenu);
            Assert.Null(GetGridCell(waveTableView, "GruntCount", RowIndex).ContextMenu);
        });
    }

    [Fact]
    public void CopyingARowFromTheMenu_LetsItBePastedOverAnother()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.False(OpenRowMenu(waveTableView, RowIndex).PasteItem.IsEnabled);
            Edit(waveTableView, "GruntCount", "77");

            Click(OpenRowMenu(waveTableView, RowIndex).CopyItem);
            var waveRowMenu = OpenRowMenu(waveTableView, RowIndex + 1);
            Assert.True(waveRowMenu.PasteItem.IsEnabled);
            Click(waveRowMenu.PasteItem);

            var pastedRow = ((WaveTableViewModel)waveTableView.DataContext).Rows[RowIndex + 1];
            Assert.Equal("77", pastedRow.Cells.Single(cell => cell.Name == "GruntCount").Text);
            Assert.All(waveTableView.WaveGrid.SelectedCells, cell => Assert.Same(pastedRow, cell.Item));
            Assert.Equal(waveTableView.WaveGrid.Columns.Count, waveTableView.WaveGrid.SelectedCells.Count);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Extended, WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Classic, WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.Extended, WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void ARowCopiedFromAnotherTable_CannotBePasted(string copiedFileName, string pastedFileName)
    {
        var waveRowClipboard = new InMemoryWaveRowClipboard();
        RunOnWindowThread(waveTableView => Click(OpenRowMenu(waveTableView, RowIndex).CopyItem), copiedFileName, waveRowClipboard);

        RunOnWindowThread(waveTableView =>
        {
            var waveRowMenu = OpenRowMenu(waveTableView, RowIndex + 1);
            Assert.False(waveRowMenu.PasteItem.IsEnabled);

            Click(waveRowMenu.PasteItem);

            Assert.False(((WaveTableViewModel)waveTableView.DataContext).HasUnsavedChanges);
        }, pastedFileName, waveRowClipboard);
    }

    [Theory]
    [InlineData("GruntCount", "GruntCount")]
    [InlineData("ElectrodeType", "ElectrodeType")]
    [InlineData("WaveNumber", null)]
    public void DoubleClickingACell_OpensTheDialogOnItsValue(string parameterName, string? selectedValueName)
    {
        var fakeWaveDialog = new FakeWaveDialog();
        RunOnWindowThread(waveTableView =>
        {
            Assert.True(IsDoubleClickHandled(waveTableView, parameterName));

            Assert.True(fakeWaveDialog.WasShown);
            Assert.Equal(selectedValueName, fakeWaveDialog.SelectedValueName);
        }, fakeWaveDialog: fakeWaveDialog);
    }

    [Fact]
    public void DoubleClickingAValueThatHasNoTab_LeavesItToTheGrid()
    {
        var fakeWaveDialog = new FakeWaveDialog();
        RunOnWindowThread(waveTableView =>
        {
            Assert.False(IsDoubleClickHandled(waveTableView, FakeWaveDialog.MissingValueName));

            Assert.False(fakeWaveDialog.WasShown);
            Assert.True(fakeWaveDialog.WasClosed);
        }, fakeWaveDialog: fakeWaveDialog);
    }

    [Fact]
    public void DoubleClickingWhileACellIsBeingEdited_TakesWhatIsInItFirst()
    {
        RunOnWindowThread(waveTableView =>
        {
            Edit(waveTableView, "GruntCount", "77");

            IsDoubleClickHandled(waveTableView, "HulkCount");

            Assert.Equal("77", GetCell(waveTableView, "GruntCount").Text);
        });
    }

    /// <summary>Double-clicks a cell, and says whether that did something other than what the grid does by itself.</summary>
    private static bool IsDoubleClickHandled(WaveTableView waveTableView, string parameterName)
    {
        var mouseButtonEventArgs = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Control.PreviewMouseDoubleClickEvent };
        GetGridCell(waveTableView, parameterName, RowIndex).RaiseEvent(mouseButtonEventArgs);
        return mouseButtonEventArgs.Handled;
    }

    /// <summary>Does what opening the menu on a wave's number does, without putting it on the screen.</summary>
    private static WaveRowMenu OpenRowMenu(WaveTableView waveTableView, int rowIndex)
    {
        var gridCell = GetGridCell(waveTableView, "WaveNumber", rowIndex);
        var waveRowMenu = (WaveRowMenu)gridCell.ContextMenu!;
        waveRowMenu.PlacementTarget = gridCell;
        waveRowMenu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent));
        return waveRowMenu;
    }

    private static void Click(MenuItem menuItem)
    {
        menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static DataGridCell GetGridCell(WaveTableView waveTableView, string parameterName, int rowIndex)
    {
        var columnIndex = GetColumnIndex(waveTableView, parameterName);
        var content = waveTableView.WaveGrid.Columns[columnIndex].GetCellContent(waveTableView.WaveGrid.Items[rowIndex]);
        return (DataGridCell)content.Parent;
    }

    private static int GetColumnIndex(WaveTableView waveTableView, string parameterName)
    {
        return ((WaveTableViewModel)waveTableView.DataContext).Parameters.ToList().FindIndex(waveParameter => waveParameter.Name == parameterName);
    }

    private static string[] GetHeadings(WaveTableView waveTableView)
    {
        return [.. waveTableView.WaveGrid.Columns.Select(column => ((TextBlock)column.Header).Text)];
    }

    /// <summary>Opens a cell and puts a value in it, without ending the editing.</summary>
    private static void Edit(WaveTableView waveTableView, string parameterName, string text)
    {
        var (row, column) = Select(waveTableView, parameterName);
        Assert.True(waveTableView.WaveGrid.BeginEdit());

        var content = column.GetCellContent(row);
        if (content is ComboBox comboBox)
            comboBox.SelectedItem = text;
        else
            Assert.IsType<TextBox>(content).Text = text;
    }

    /// <summary>Makes a cell the current one.</summary>
    private static (object Row, DataGridColumn Column) Select(WaveTableView waveTableView, string parameterName)
    {
        var column = waveTableView.WaveGrid.Columns[GetColumnIndex(waveTableView, parameterName)];
        var row = waveTableView.WaveGrid.Items[RowIndex];
        waveTableView.WaveGrid.Focus();
        waveTableView.WaveGrid.ScrollIntoView(row, column);
        waveTableView.WaveGrid.CurrentCell = new DataGridCellInfo(row, column);
        return (row, column);
    }

    private static void Press(WaveTableView waveTableView, Key key)
    {
        var target = waveTableView.WaveGrid.CurrentColumn.GetCellContent(waveTableView.WaveGrid.CurrentItem);
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(target)!, 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
    }

    private static WaveCellViewModel GetCell(WaveTableView waveTableView, string parameterName)
    {
        var waveTableViewModel = (WaveTableViewModel)waveTableView.DataContext;
        return waveTableViewModel.Rows[RowIndex].Cells.Single(cell => cell.Name == parameterName);
    }

    /// <summary>Shows a table in a window, off the screen, and does something with it.</summary>
    private static void RunOnWindowThread(Action<WaveTableView> action, string fileName = WaveTableFileNames.Extended, InMemoryWaveRowClipboard? waveRowClipboard = null,
        FakeWaveDialog? fakeWaveDialog = null)
    {
        WindowThread.Run(() =>
        {
            var waveTableFolderViewModel = WaveTableFolderViewModel.Load(Path.Combine(AppContext.BaseDirectory, "Waves"));
            var waveTableViewModel = waveTableFolderViewModel.WaveTables.Single(waveTable => Path.GetFileName(waveTable.FilePath) == fileName);
            var waveTableView = new WaveTableView(waveTableViewModel, waveRowClipboard ?? new InMemoryWaveRowClipboard(), _ => fakeWaveDialog ?? new FakeWaveDialog());
            var window = new Window { Content = waveTableView, Width = 3000, Height = 600, Left = -10000, ShowInTaskbar = false, ShowActivated = false };
            window.Show();
            action(waveTableView);
            window.Close();
        });
    }
}
