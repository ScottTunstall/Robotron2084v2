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

    private static readonly string[] CharacterTabTitles = ["Family members", "Electrodes", "Grunts", "Hulks", "Spheroids", "Enforcers", "Brains", "Quarks", "Tanks"];

    [Fact]
    public void TheClassicDialog_HasATabForEachKindOfCharacter()
    {
        RunWithDialog(WaveTableFileNames.Classic, (waveDialog, _) => Assert.Equal(CharacterTabTitles, GetTabTitles(waveDialog)));
    }

    [Theory]
    [InlineData(WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void AnExtendedDialog_HasATabForTheWaveItself_BeforeTheCharacters(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, _) => Assert.Equal(CharacterTabTitles.Prepend("Wave"), GetTabTitles(waveDialog)));
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, new[] { "WaveNumber" })]
    [InlineData(WaveTableFileNames.Extended, new[] { "WaveNumber", "BerzerkRobotCount", "BerzerkRobotReserveCount" })]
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
    public void EachControl_ShowsTheValueItIsNamedAfter_AndSaysWhatTheGridSays(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            ShowAndClick(waveDialog, "Cancel", () =>
            {
                foreach (var cell in waveRowViewModel.Cells.Where(cell => ((IWaveDialog)waveDialog).HasValue(cell.Name)))
                    AssertShows(cell, (Control)waveDialog.FindName(cell.Name));
            });
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, "MaxEnforcersPerSpheroid", "The most enforcers one spheroid can drop")]
    [InlineData(WaveTableFileNames.Classic, "MaxTanksPerQuark", "The most tanks one quark can drop")]
    [InlineData(WaveTableFileNames.Extended, "MaxEnforcersPerSpheroid", "The most enforcers one spheroid can drop")]
    [InlineData(WaveTableFileNames.Extended, "MaxTanksPerQuark", "The most tanks one quark can drop")]
    public void TheMostDrops_SaysWhatIsDropped(string fileName, string controlName, string toolTipStart)
    {
        RunWithDialog(fileName, (waveDialog, _) =>
        {
            ShowAndClick(waveDialog, "Cancel", () =>
            {
                var control = (Control)waveDialog.FindName(controlName);
                var toolTip = (string)((FrameworkElement)control.Parent).ToolTip;

                Assert.StartsWith(toolTipStart, toolTip);
                Assert.Contains("This number will be multiplied by 2", toolTip);
            });
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic, "BrainFireDelay", "Brains")]
    [InlineData(WaveTableFileNames.Extended, "ElectrodeType", "Electrodes")]
    [InlineData(WaveTableFileNames.Extended, "QuarkReserveCount", "Quarks")]
    [InlineData(WaveTableFileNames.Extended, "IsBonusWave", "Wave")]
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
    public void ChoosingOk_IsOneChange_HoweverManyValuesWereChanged(string fileName)
    {
        RunWithDialog(fileName, (waveDialog, waveRowViewModel) =>
        {
            var changeCount = 0;
            waveRowViewModel.Changed += (_, _) => changeCount++;

            ShowAndClick(waveDialog, "OK", () =>
            {
                ((TextBox)waveDialog.FindName("GruntCount")).Text = "31";
                ((TextBox)waveDialog.FindName("HulkCount")).Text = "9";
                ((ComboBox)waveDialog.FindName("ElectrodeType")).SelectedItem = "Spiral";
            });

            Assert.Equal(["31", "9", "Spiral"], new[] { "GruntCount", "HulkCount", "ElectrodeType" }.Select(name => waveRowViewModel[name].Text));
            Assert.Equal(1, changeCount);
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

    [Fact]
    public void AnExtendedDialog_ShowsTheWavesNumber_AsPlainTextThatCannotBeChanged()
    {
        RunWithDialog(WaveTableFileNames.Extended, (waveDialog, _) =>
        {
            ShowAndClick(waveDialog, "Cancel", () =>
            {
                var waveNumber = Assert.IsType<TextBlock>(waveDialog.FindName("WaveNumber"));

                Assert.Equal((RowIndex + 1).ToString(), waveNumber.Text);
            });
        });
    }

    [Fact]
    public void ATimeLimit_CanOnlyBeGivenToABonusWave()
    {
        RunWithDialog(WaveTableFileNames.Extended, (waveDialog, waveRowViewModel) =>
        {
            ShowAndClick(waveDialog, "OK", () =>
            {
                var timeLimit = (TextBox)waveDialog.FindName("TimeLimitInSeconds");
                Assert.False(timeLimit.IsEnabled);

                ((CheckBox)waveDialog.FindName("IsBonusWave")).IsChecked = true;
                Assert.True(timeLimit.IsEnabled);
                timeLimit.Text = "45";
            });

            Assert.True(waveRowViewModel["IsBonusWave"].Checked);
            Assert.Equal("45", waveRowViewModel["TimeLimitInSeconds"].Text);
        });
    }

    private static void AssertShows(WaveCellViewModel cell, Control control)
    {
        var valuePanel = (StackPanel)control.Parent;

        Assert.Equal($"[{cell.Name}].{GetBoundPropertyName(control)}", GetBindingPath(control));
        Assert.Equal(cell.Description, valuePanel.ToolTip);
        Assert.Equal(cell.Label, valuePanel.Children.OfType<Label>().Single().Content);
    }

    private static string GetBoundPropertyName(Control control)
    {
        return control is CheckBox ? "Checked" : "Text";
    }

    /// <summary>Shows the dialog as the editor does, types a number of grunts in it, and ends it with one of its buttons.</summary>
    private static void ChangeGruntsAndClick(Window waveDialog, string gruntCount, string buttonText)
    {
        ShowAndClick(waveDialog, buttonText, () => ((TextBox)waveDialog.FindName("GruntCount")).Text = gruntCount);
    }

    /// <summary>Shows the dialog as the editor does, does something while it is on the screen, and ends it with one of its buttons.</summary>
    /// <remarks>The controls only have their values once it is on the screen.</remarks>
    private static void ShowAndClick(Window waveDialog, string buttonText, Action action)
    {
        waveDialog.WindowStartupLocation = WindowStartupLocation.Manual;
        waveDialog.Left = -10000;
        waveDialog.ContentRendered += (_, _) =>
        {
            action();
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

    private static IEnumerable<string> GetTabTitles(Window waveDialog)
    {
        return GetTabs(waveDialog).Select(tabItem => (string)tabItem.Header);
    }

    private static string GetBindingPath(Control control)
    {
        var property = control switch
        {
            ComboBox => Selector.SelectedItemProperty,
            CheckBox => ToggleButton.IsCheckedProperty,
            _ => TextBox.TextProperty
        };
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
