using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Robotron2084.Waves;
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
    public void TheClassicTable_ShowsNothingAboutBonusWaves()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(WaveParameter.All.Count(waveParameter => WaveTableFormat.Classic.Has(waveParameter.Name)), waveTableView.WaveGrid.Columns.Count);
            Assert.DoesNotContain("Is\nSpecial\nWave", GetHeadings(waveTableView));
            Assert.DoesNotContain("Say\nBonus\nWave", GetHeadings(waveTableView));
            Assert.False(waveTableView.RescuesBox.IsVisible);
        }, WaveTableFileNames.Classic);
    }

    [Fact]
    public void AnExtendedTable_ShowsEverything()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(WaveParameter.All.Length, waveTableView.WaveGrid.Columns.Count);
            Assert.Contains("Is\nSpecial\nWave", GetHeadings(waveTableView));
            Assert.Contains("Say\nBonus\nWave", GetHeadings(waveTableView));
            Assert.True(waveTableView.RescuesBox.IsVisible);
        });
    }

    private static string[] GetHeadings(WaveTableView waveTableView)
    {
        return [.. waveTableView.WaveGrid.Columns.Select(column => ((TextBlock)column.Header).Text)];
    }

    /// <summary>Opens a cell and puts a value in it, without ending the editing.</summary>
    private static void Edit(WaveTableView waveTableView, string parameterName, string text)
    {
        var columnIndex = WaveParameter.All.ToList().FindIndex(waveParameter => waveParameter.Name == parameterName);
        var column = waveTableView.WaveGrid.Columns[columnIndex];
        var row = waveTableView.WaveGrid.Items[RowIndex];
        waveTableView.WaveGrid.Focus();
        waveTableView.WaveGrid.ScrollIntoView(row, column);
        waveTableView.WaveGrid.CurrentCell = new DataGridCellInfo(row, column);
        Assert.True(waveTableView.WaveGrid.BeginEdit());

        var content = column.GetCellContent(row);
        if (content is ComboBox comboBox)
            comboBox.SelectedItem = text;
        else
            Assert.IsType<TextBox>(content).Text = text;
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

    /// <summary>Shows a table in a window, off the screen, and does something with it. WPF needs a thread of its own kind for that.</summary>
    private static void RunOnWindowThread(Action<WaveTableView> action, string fileName = WaveTableFileNames.Extended)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, "Waves", fileName);
                var waveTableView = new WaveTableView(WaveTableViewModel.Load(fileName, path, WaveTableFormat.Get(fileName)));
                var window = new Window { Content = waveTableView, Width = 3000, Height = 600, Left = -10000, ShowInTaskbar = false, ShowActivated = false };
                window.Show();
                action(waveTableView);
                window.Close();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }

            Dispatcher.CurrentDispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
