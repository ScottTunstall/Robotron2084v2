using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>The menu offers all the tables or one at a time, and each choice says what it will do before it is done.</summary>
public sealed class ResetToDefaultsMenuItemTests
{
    [Fact]
    public void TheMenu_OffersAllTheTables_AndThenEachOne()
    {
        WindowThread.Run(() =>
        {
            var menuTexts = GetItems(CreateMenu()).Select(menuItem => ((string)menuItem.Header).Replace("_", "")).ToArray();

            Assert.Equal(["All", "Classic Mode", "Extended Mode (Single Player)", "Extended Mode (Two Player Simultaneous)"], menuTexts);
        });
    }

    [Fact]
    public void EachChoice_HasAKeyOfItsOwn()
    {
        WindowThread.Run(() =>
        {
            var keys = GetItems(CreateMenu()).Select(menuItem => new AccessText { Text = (string)menuItem.Header }.AccessKey).ToArray();

            Assert.Equal(['A', 'C', 'E', 'T'], keys);
        });
    }

    [Theory]
    [InlineData(0, new[] { 0, 1, 2 })]
    [InlineData(1, new[] { 0 })]
    [InlineData(2, new[] { 1 })]
    [InlineData(3, new[] { 2 })]
    public void PickingAChoice_SaysWhichTablesItIsFor(int itemIndex, int[] tableIndexes)
    {
        WindowThread.Run(() =>
        {
            var resetToDefaultsMenuItem = CreateMenu();
            List<WaveTableReset> pickedResets = [];
            resetToDefaultsMenuItem.ResetPicked += (_, waveTableReset) => pickedResets.Add(waveTableReset);

            GetItems(resetToDefaultsMenuItem)[itemIndex].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            Assert.Equal(tableIndexes.Select(i => WaveTableCatalog.PlayableTables[i]), Assert.Single(pickedResets).WaveTableDefinitions);
        });
    }

    [Fact]
    public void TheQuestion_SaysWhatWillHappen_ThenAsksAfterAnEmptyLine()
    {
        var waveTableReset = new WaveTableReset("_Mine", [WaveTableCatalog.PlayableTables[1]]);

        var question = waveTableReset.GetQuestion(@"C:\Waves");

        Assert.EndsWith($".{Environment.NewLine}{Environment.NewLine}Are you sure?", question);
        Assert.Contains("EXTENDED: one player / two player alternate", question);
        Assert.Contains(@"C:\Waves", question);
        Assert.DoesNotContain("CLASSIC", question);
        Assert.DoesNotContain("simultaneous", question);
    }

    [Fact]
    public void TheQuestion_HasAnEmptyLineBetweenItsParagraphs()
    {
        var question = new WaveTableReset("_All", WaveTableCatalog.PlayableTables).GetQuestion(@"C:\Waves");

        var paragraphs = question.Split(Environment.NewLine + Environment.NewLine);

        Assert.Equal(4, paragraphs.Length);
        Assert.StartsWith("The waves of these games", paragraphs[0]);
        Assert.StartsWith("The files are in", paragraphs[1]);
        Assert.StartsWith("Every change made to", paragraphs[2]);
        Assert.Contains("Edit > Undo brings them back", paragraphs[2]);
        Assert.Equal("Are you sure?", paragraphs[3]);
    }

    private static ResetToDefaultsMenuItem CreateMenu()
    {
        var resetToDefaultsMenuItem = new ResetToDefaultsMenuItem();
        resetToDefaultsMenuItem.SetTables(WaveTableCatalog.PlayableTables);
        return resetToDefaultsMenuItem;
    }

    private static MenuItem[] GetItems(ResetToDefaultsMenuItem resetToDefaultsMenuItem)
    {
        return [.. resetToDefaultsMenuItem.Items.Cast<MenuItem>()];
    }
}
