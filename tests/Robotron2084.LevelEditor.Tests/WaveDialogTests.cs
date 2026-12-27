using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Each game's dialog changes the values of one wave, and only when the changes are kept.</summary>
public sealed class WaveDialogTests
{
    private const int RowIndex = 2;

    private static readonly string[] TabTitles = ["Family members", "Electrodes", "Grunts", "Hulks", "Spheroids", "Enforcers", "Brains", "Quarks", "Tanks"];

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    public void TheDialog_HasATabForEachKindOfCharacter(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, _) => Assert.Equal(TabTitles, GetTabs(waveDialog).Select(tabItem => (string)tabItem.Header)));
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, new[] { "WaveNumber" })]
    [InlineData(WaveTableFileNames.Extended,
        new[] { "WaveNumber", "IsSpecialWave", "IsBonusWave", "TimeLimitInSeconds", "BerzerkRobotCount", "BerzerkRobotReserveCount", "Openings", "BerzerkSpeak" })]
    public void EveryValueThatBelongsOnATab_IsInTheDialog(string fileName, string[] namesNotInDialog)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            var missingNames = waveRowViewModel.Cells.Select(cell => cell.Name).Where(name => !((IWaveDialog)waveDialog).HasValue(name));
            Assert.Equal(namesNotInDialog, missingNames);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    public void EachControl_ShowsTheValueItIsNamedAfter_AndHasAToolTip(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            foreach (var cell in waveRowViewModel.Cells.Where(cell => ((IWaveDialog)waveDialog).HasValue(cell.Name)))
            {
                var control = (Control)waveDialog.FindName(cell.Name);
                Assert.Equal($"[{cell.Name}].Text", GetBindingPath(control));
                Assert.NotEmpty((string)((FrameworkElement)control.Parent).ToolTip);
            }
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, "MaxDropsX2", "The most enforcers a spheroid may drop")]
    [InlineData(WaveTableFileNames.Classic, "QuarkMaxDropsX2", "The most tanks a quark may drop")]
    [InlineData(WaveTableFileNames.Extended, "MaxDropsX2", "The most enforcers a spheroid may drop")]
    [InlineData(WaveTableFileNames.Extended, "QuarkMaxDropsX2", "The most tanks a quark may drop")]
    public void TheMostDrops_SaysWhatIsDropped(string fileName, string controlName, string toolTipStart)
    {
        RunWithDialog(fileName, (waveDialog, _) =>
        {
            var control = (Control)waveDialog.FindName(controlName);

            Assert.StartsWith(toolTipStart, (string)((FrameworkElement)control.Parent).ToolTip);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, "BrainFireDelay", "Brains")]
    [InlineData(WaveTableFileNames.Extended, "ElectrodeType", "Electrodes")]
    [InlineData(WaveTableFileNames.Extended, "QuarkReserveCount", "Quarks")]
    public void TheDialog_StartsOnTheValueItIsGiven(string fileName, string parameterName, string tabTitle)
    {
        RunWithDialog(fileName, (waveDialog, _) =>
        {
            ((IWaveDialog)waveDialog).SelectValue(parameterName);

            Assert.Equal(tabTitle, GetTabs(waveDialog).Single(tabItem => tabItem.IsSelected).Header);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, typeof(ClassicElectrodeType))]
    [InlineData(WaveTableFileNames.Extended, typeof(ExtendedElectrodeType))]
    public void TheElectrodeTypes_AreTheOnesOfTheTablesOwnGame(string fileName, Type electrodeType)
    {
        RunWithDialog(fileName, (waveDialog, _) =>
        {
            var names = ((ComboBox)waveDialog.FindName("ElectrodeType")).Items.Cast<string>();

            Assert.Equal(Enum.GetNames(electrodeType), names);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, "OK", "31")]
    [InlineData(WaveTableFileNames.Extended, "OK", "31")]
    [InlineData(WaveTableFileNames.Extended, "OK", "lots")]
    public void ChoosingOk_ChangesTheWave(string fileName, string buttonText, string gruntCount)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            ChangeGruntsAndClick(waveDialog, gruntCount, buttonText);

            Assert.Equal(gruntCount, waveRowViewModel["GruntCount"].Text);
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    public void ChoosingCancel_LeavesTheWaveAsItWas(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            var before = waveRowViewModel.GetTexts();

            ChangeGruntsAndClick(waveDialog, "31", "Cancel");

            Assert.Equal(before, waveRowViewModel.GetTexts());
        });
    }

    /// <summary>Shows the dialog as the editor does, types a number of grunts in it, and ends it with one of its buttons.</summary>
    private static void ChangeGruntsAndClick(Window waveDialog, string gruntCount, string buttonText)
    {
        waveDialog.WindowStartupLocation = WindowStartupLocation.Manual;
        waveDialog.Left = -10000;
        waveDialog.ContentRendered += (_, _) =>
        {
            ((TextBox)waveDialog.FindName("GruntCount")).Text = gruntCount;
            var buttons = LogicalTreeHelper.GetChildren((DependencyObject)waveDialog.Content).OfType<StackPanel>().Single().Children.OfType<Button>();
            var button = buttons.Single(candidate => (string)candidate.Content == buttonText);
            ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
        };
        waveDialog.ShowDialog();
    }

    private static TabItem[] GetTabs(Window waveDialog)
    {
        return [.. LogicalTreeHelper.GetChildren((DependencyObject)waveDialog.Content).OfType<TabControl>().Single().Items.Cast<TabItem>()];
    }

    private static string GetBindingPath(Control control)
    {
        var property = control is ComboBox ? Selector.SelectedItemProperty : TextBox.TextProperty;
        return control.GetBindingExpression(property)!.ParentBinding.Path.Path;
    }

    /// <summary>Makes the dialog of a table's own game for one of its waves, and does something with both.</summary>
    private static void RunWithDialog(string fileName, Action<Window, WaveRowViewModel> action)
    {
        WindowThread.Run(() =>
        {
            var waveTables = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables;
            var waveTableViewModel = waveTables.Single(waveTable => Path.GetFileName(waveTable.FilePath) == fileName);
            var waveRowViewModel = waveTableViewModel.Rows[RowIndex];
            var waveDialog = (Window)waveTableViewModel.CreateDialog(waveRowViewModel);
            action(waveDialog, waveRowViewModel);
            waveDialog.Close();
        });
    }
}
