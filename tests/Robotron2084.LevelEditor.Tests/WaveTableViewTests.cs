using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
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

    [Theory]
    [InlineData("GruntCount", typeof(TextBox))]
    [InlineData("ElectrodeType", typeof(ComboBox))]
    public void PressingEnterOnACell_StartsEditingIt(string parameterName, Type editorType)
    {
        RunOnWindowThread(waveTableView =>
        {
            var (row, column) = Select(waveTableView, parameterName);

            Press(waveTableView, Key.Enter);

            Assert.True(GetGridCell(waveTableView, parameterName, RowIndex).IsEditing);
            Assert.IsType(editorType, column.GetCellContent(row));
        });
    }

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void PressingEnterOnACellWithAList_ShowsTheList_AndEnterClosesItAgain(string fileName)
    {
        RunOnWindowThread(waveTableView =>
        {
            var (row, column) = Select(waveTableView, "ElectrodeType");

            Press(waveTableView, Key.Enter);
            WaitUntilIdle();

            var comboBox = Assert.IsType<ComboBox>(column.GetCellContent(row));
            Assert.True(comboBox.IsDropDownOpen);

            Press(waveTableView, Key.Enter);
            Assert.False(comboBox.IsDropDownOpen);
            Assert.True(GetGridCell(waveTableView, "ElectrodeType", RowIndex).IsEditing);

            Press(waveTableView, Key.Enter);
            Assert.False(GetGridCell(waveTableView, "ElectrodeType", RowIndex).IsEditing);
            Assert.Same(waveTableView.WaveGrid.Items[RowIndex + 1], waveTableView.WaveGrid.CurrentItem);
        }, fileName);
    }

    [Fact]
    public void PressingEnterOnACheckBoxCell_MovesTheKeyboardToTheCheckBox()
    {
        RunOnWindowThread(waveTableView =>
        {
            Select(waveTableView, "IsBonusWave");

            Press(waveTableView, Key.Enter);

            var gridCell = GetGridCell(waveTableView, "IsBonusWave", RowIndex);
            Assert.True(gridCell.IsEditing);
            Assert.True(GetDescendants(gridCell).OfType<CheckBox>().Single().IsFocused);
        });
    }

    [Theory]
    [InlineData("GruntCount")]
    [InlineData("IsBonusWave")]
    public void PressingEnterAgain_EndsTheEditing_AndMovesToTheCellBelow(string parameterName)
    {
        RunOnWindowThread(waveTableView =>
        {
            Select(waveTableView, parameterName);

            Press(waveTableView, Key.Enter);
            Press(waveTableView, Key.Enter);

            Assert.False(GetGridCell(waveTableView, parameterName, RowIndex).IsEditing);
            Assert.False(GetGridCell(waveTableView, parameterName, RowIndex + 1).IsEditing);
            Assert.Same(waveTableView.WaveGrid.Items[RowIndex + 1], waveTableView.WaveGrid.CurrentItem);
        });
    }

    [Theory]
    [InlineData("WaveNumber")]
    [InlineData("TimeLimitInSeconds")]
    public void PressingEnterOnACellThatCannotBeEdited_MovesToTheCellBelow(string parameterName)
    {
        RunOnWindowThread(waveTableView =>
        {
            Select(waveTableView, parameterName);

            Press(waveTableView, Key.Enter);

            Assert.False(GetGridCell(waveTableView, parameterName, RowIndex).IsEditing);
            Assert.Same(waveTableView.WaveGrid.Items[RowIndex + 1], waveTableView.WaveGrid.CurrentItem);
        });
    }

    [Fact]
    public void TypingInTheGrid_LeavesUndoToTheEditor()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.False(waveTableView.IsCellBeingEdited);
            var (row, column) = Select(waveTableView, "GruntCount");
            Edit(waveTableView, "GruntCount", "77");
            waveTableView.RepeatedCountBox.Text = "3";

            Assert.True(waveTableView.IsCellBeingEdited);
            Assert.False(ApplicationCommands.Undo.CanExecute(null, column.GetCellContent(row)));
            Assert.False(ApplicationCommands.Undo.CanExecute(null, waveTableView.RepeatedCountBox));

            waveTableView.FinishEditing();
            Assert.False(waveTableView.IsCellBeingEdited);
        });
    }

    [Theory]
    [InlineData("GruntCount", "77")]
    [InlineData("GruntCount", "lots")]
    [InlineData("ElectrodeType", "Spiral")]
    public void EditingACell_IsOneChange_MadeWhenTheEditingEnds(string parameterName, string text)
    {
        RunOnWindowThread(waveTableView =>
        {
            var changeCount = 0;
            ((WaveTableViewModel)waveTableView.DataContext).Changed += (_, _) => changeCount++;

            Edit(waveTableView, parameterName, text);
            Assert.Equal(0, changeCount);
            waveTableView.FinishEditing();

            Assert.Equal(1, changeCount);
        });
    }

    [Fact]
    public void ClickingACheckBox_IsOneChange()
    {
        RunOnWindowThread(waveTableView =>
        {
            var changeCount = 0;
            ((WaveTableViewModel)waveTableView.DataContext).Changed += (_, _) => changeCount++;

            GetDescendants(GetGridCell(waveTableView, "IsBonusWave", RowIndex)).OfType<CheckBox>().Single().IsChecked = true;

            Assert.Equal(1, changeCount);
        });
    }

    [Fact]
    public void FinishingEditing_FinishesTypingTheNumberOfWavesToRepeat()
    {
        RunOnWindowThread(waveTableView =>
        {
            var finishedCount = 0;
            ((WaveTableViewModel)waveTableView.DataContext).TypingFinished += (_, _) => finishedCount++;

            waveTableView.FinishEditing();

            Assert.Equal(1, finishedCount);
        });
    }

    [Fact]
    public void AValueThatIsShown_IsTheOnlyOneSelected_AndHasTheKeyboard()
    {
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 2);
            waveTableView.RepeatedCountBox.Focus();

            waveTableView.ShowCell(GetRow(waveTableView, 40), "QuarkMaxSpeed");

            Assert.Empty(waveTableView.WaveGrid.SelectedItems);
            var selectedCell = Assert.Single(waveTableView.WaveGrid.SelectedCells);
            Assert.Same(GetRow(waveTableView, 40), selectedCell.Item);
            Assert.Equal(GetColumnIndex(waveTableView, "QuarkMaxSpeed"), waveTableView.WaveGrid.Columns.IndexOf(selectedCell.Column));
            Assert.Same(selectedCell.Item, waveTableView.WaveGrid.CurrentCell.Item);
            Assert.Same(selectedCell.Column, waveTableView.WaveGrid.CurrentCell.Column);
            Assert.Same(GetGridCell(waveTableView, "QuarkMaxSpeed", 40), FocusManager.GetFocusedElement(Window.GetWindow(waveTableView)!));
        });
    }

    [Fact]
    public void ACellBeingEdited_IsTaken_WhicheverTabIsShown()
    {
        WindowThread.Run(() =>
        {
            var waveTables = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables;
            var waveTableViews = waveTables.Select(waveTable => new WaveTableView(waveTable, new InMemoryWaveRowClipboard(), _ => new FakeWaveDialog())).ToArray();
            var tabControl = CreateTabControl(waveTableViews);
            var window = new Window { Content = tabControl, Width = 3000, Height = 600, Left = -10000, ShowInTaskbar = false, ShowActivated = false };
            window.Show();

            int[] tabIndexes = [0, 2, 0, 1];
            for (var i = 0; i < tabIndexes.Length; i++)
            {
                tabControl.SelectedIndex = tabIndexes[i];
                window.UpdateLayout();
                Edit(waveTableViews[tabIndexes[i]], "GruntCount", $"{70 + i}");
                waveTableViews[tabIndexes[i]].RepeatedCountBox.Text = $"{10 + i}";
            }

            foreach (var waveTableView in waveTableViews)
                waveTableView.FinishEditing();

            Assert.Equal(["72", "73", "71"], waveTableViews.Select(waveTableView => GetCell(waveTableView, "GruntCount").Text));
            Assert.Equal(["12", "13", "11"], waveTables.Select(waveTable => waveTable.RepeatedCount.Text));
            window.Close();
        });
    }

    [Fact]
    public void EachTable_ShowsItsOwnColumns()
    {
        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(typeof(ClassicWaveTableRow).GetProperties().Length, waveTableView.WaveGrid.Columns.Count);
            Assert.DoesNotContain("Grunts\nHeld\nBack", GetHeadings(waveTableView));
        }, WaveTableFileNames.Classic);

        RunOnWindowThread(waveTableView =>
        {
            Assert.Equal(typeof(ExtendedWaveTableRow).GetProperties().Length, waveTableView.WaveGrid.Columns.Count);
            Assert.Contains("Grunts\nHeld\nBack", GetHeadings(waveTableView));
        });
    }

    [Fact]
    public void TheNoteAboutRepeatedWaves_FollowsWhatIsTyped()
    {
        RunOnWindowThread(waveTableView =>
        {
            waveTableView.RepeatedCountBox.Text = "20";
            Assert.StartsWith("Wave 41 plays wave 21 again", waveTableView.RepeatNote.Text);

            waveTableView.RepeatedCountBox.Text = "40";
            Assert.StartsWith("Wave 41 plays wave 1 again", waveTableView.RepeatNote.Text);
        }, WaveTableFileNames.Classic);
    }

    [Fact]
    public void AnExtendedTable_StartsWithItsNumber_ItsElectrodeType_AndWhatKindOfWaveItIs()
    {
        RunOnWindowThread(waveTableView =>
            Assert.Equal(["Wave\nNumber", "Electrode\nType", "Special\nWave", "Bonus\nWave", "Time\nLimit\nIn\nSeconds", "Grunt\nCount"], GetHeadings(waveTableView).Take(6)));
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

    [Theory]
    [InlineData(WaveTableFileNames.Classic)]
    [InlineData(WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void EveryTable_StartsWithABlankColumn_AndOnlyThatHasTheMenuForTheRow(string fileName)
    {
        RunOnWindowThread(waveTableView =>
        {
            var rowHeader = GetRowHeader(waveTableView, RowIndex);

            Assert.True(rowHeader.IsVisible);
            Assert.Null(rowHeader.Content);
            Assert.Equal(0, rowHeader.TranslatePoint(new Point(0, 0), waveTableView.WaveGrid).X, 1.0);
            Assert.IsType<WaveRowMenu>(rowHeader.ContextMenu);
            Assert.IsNotType<WaveRowMenu>(GetGridCell(waveTableView, "WaveNumber", RowIndex).ContextMenu);
        }, fileName);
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

            Assert.Equal("77", GetRow(waveTableView, RowIndex + 1)["GruntCount"].Text);
            Assert.Equal([RowIndex + 1], GetSelectedRowIndexes(waveTableView));
        });
    }

    [Fact]
    public void HoldingShift_SelectsEveryRowBetweenTwoClicks()
    {
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 9);
            ClickRowHeader(waveTableView, 5);
            Assert.Equal([5], GetSelectedRowIndexes(waveTableView));

            KeyboardOfThread.Hold(Key.LeftShift, () => ClickRowHeader(waveTableView, 2));

            Assert.Equal([2, 3, 4, 5], GetSelectedRowIndexes(waveTableView));
        });
    }

    [Fact]
    public void TheMenu_IsForEverySelectedRow_UnlessItIsOpenedOnAnother()
    {
        var waveRowClipboard = new InMemoryWaveRowClipboard();
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 5);
            KeyboardOfThread.Hold(Key.LeftShift, () => ClickRowHeader(waveTableView, 3));

            Click(OpenRowMenu(waveTableView, 4).CopyItem);
            Assert.Equal(["Wave Number", "4", "5", "6"], GetFirstColumn(waveRowClipboard));

            Click(OpenRowMenu(waveTableView, 8).PasteItem);
            Assert.Equal([8, 9, 10], GetSelectedRowIndexes(waveTableView));
            Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(GetRow(waveTableView, 3 + i).GetTexts()[1..], GetRow(waveTableView, 8 + i).GetTexts()[1..]));
        }, waveRowClipboard: waveRowClipboard);
    }

    [Fact]
    public void TheMenu_StartsWithEditRow_InBold_AndShowsAKeyForEveryOption()
    {
        RunOnWindowThread(waveTableView =>
        {
            var menuItems = OpenRowMenu(waveTableView, RowIndex).Items.Cast<MenuItem>().ToArray();

            Assert.Equal(["_Edit Row", "_Copy Row", "_Paste Row"], menuItems.Select(menuItem => (string)menuItem.Header));
            Assert.Equal(["F2", "Ctrl+C", "Ctrl+V"], menuItems.Select(menuItem => menuItem.InputGestureText));
            Assert.Equal([true, false, false], menuItems.Select(menuItem => menuItem.FontWeight == FontWeights.Bold));
        });
    }

    [Fact]
    public void ChoosingEditRow_OpensTheDialogOfTheWaveTheMenuIsOn_WhicheverAreSelected()
    {
        List<int> editedWaveNumbers = [];
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 3);
            KeyboardOfThread.Hold(Key.LeftShift, () => ClickRowHeader(waveTableView, 6));

            Click(OpenRowMenu(waveTableView, 5).EditItem);
            Click(OpenRowMenu(waveTableView, 9).EditItem);

            Assert.Equal([6, 10], editedWaveNumbers);
        }, editedWaveNumbers: editedWaveNumbers);
    }

    [Fact]
    public void PressingF2_OpensTheDialogOfTheFirstSelectedRow()
    {
        List<int> editedWaveNumbers = [];
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 3);
            Press(waveTableView, Key.F2);
            Assert.Equal([4], editedWaveNumbers);

            ClickRowHeader(waveTableView, 9);
            Press(waveTableView, Key.F2);
            Assert.Equal([4, 10], editedWaveNumbers);

            KeyboardOfThread.Hold(Key.LeftShift, () => ClickRowHeader(waveTableView, 6));
            Press(waveTableView, Key.F2);
            Assert.Equal([4, 10, 7], editedWaveNumbers);
            Assert.False(waveTableView.IsCellBeingEdited);
        }, editedWaveNumbers: editedWaveNumbers);
    }

    [Fact]
    public void PressingF2_EditsTheCell_WhileOnlyCellsAreSelected()
    {
        List<int> editedWaveNumbers = [];
        RunOnWindowThread(waveTableView =>
        {
            Select(waveTableView, "GruntCount");

            Press(waveTableView, Key.F2);

            Assert.True(waveTableView.IsCellBeingEdited);
            Assert.Empty(editedWaveNumbers);
        }, editedWaveNumbers: editedWaveNumbers);
    }

    [Theory]
    [InlineData(MouseButton.Left, new[] { 5 })]
    [InlineData(MouseButton.Right, new int[0])]
    public void DoubleClickingTheBlankColumn_OpensTheDialog(MouseButton mouseButton, int[] expectedWaveNumbers)
    {
        List<int> editedWaveNumbers = [];
        RunOnWindowThread(waveTableView =>
        {
            var mouseButtonEventArgs = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, mouseButton) { RoutedEvent = Control.PreviewMouseDoubleClickEvent };

            GetRowHeader(waveTableView, 4).RaiseEvent(mouseButtonEventArgs);

            Assert.Equal(expectedWaveNumbers, editedWaveNumbers);
        }, editedWaveNumbers: editedWaveNumbers);
    }

    [Fact]
    public void SelectedRows_LookTheSame_WhileTheMenuHasTheFocus()
    {
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 3);
            var gridCell = GetGridCell(waveTableView, "GruntCount", 3);
            Assert.True(Selector.GetIsSelectionActive(waveTableView.WaveGrid));
            var (background, foreground) = (gridCell.Background.ToString(), gridCell.Foreground.ToString());
            Assert.NotEqual(GetGridCell(waveTableView, "GruntCount", 4).Background?.ToString(), background);

            // Anything else that takes the focus does what the menu does, without a menu on the screen.
            waveTableView.RepeatedCountBox.Focus();

            Assert.False(Selector.GetIsSelectionActive(waveTableView.WaveGrid));
            Assert.Equal([3], GetSelectedRowIndexes(waveTableView));
            Assert.Equal(background, gridCell.Background.ToString());
            Assert.Equal(foreground, gridCell.Foreground.ToString());
        });
    }

    [Fact]
    public void TheKeysForCopyingAndPasting_WorkOnRows()
    {
        var waveRowClipboard = new InMemoryWaveRowClipboard();
        RunOnWindowThread(waveTableView =>
        {
            ClickRowHeader(waveTableView, 3);
            ApplicationCommands.Copy.Execute(null, waveTableView.WaveGrid);
            Assert.Equal(["Wave Number", "4"], GetFirstColumn(waveRowClipboard));

            ClickRowHeader(waveTableView, 8);
            ApplicationCommands.Paste.Execute(null, waveTableView.WaveGrid);
            Assert.Equal(GetRow(waveTableView, 3).GetTexts()[1..], GetRow(waveTableView, 8).GetTexts()[1..]);
        }, waveRowClipboard: waveRowClipboard);
    }

    [Fact]
    public void TheKeysForCopyingAndPasting_WorkOnValues_AndFillEveryOneSelected()
    {
        RunOnWindowThread(waveTableView =>
        {
            Edit(waveTableView, "GruntCount", "77");
            waveTableView.FinishEditing();
            SelectCells(waveTableView, (RowIndex, "GruntCount"));
            ApplicationCommands.Copy.Execute(null, waveTableView.WaveGrid);

            SelectCells(waveTableView, (4, "GruntCount"), (5, "GruntCount"), (6, "ElectrodeCount"));
            ApplicationCommands.Paste.Execute(null, waveTableView.WaveGrid);

            Assert.Equal(["77", "77", "77"], [GetRow(waveTableView, 4)["GruntCount"].Text, GetRow(waveTableView, 5)["GruntCount"].Text, GetRow(waveTableView, 6)["ElectrodeCount"].Text]);
        });
    }

    [Fact]
    public void ACellBeingEdited_KeepsTheKeysForCopyingAndPasting()
    {
        RunOnWindowThread(waveTableView =>
        {
            SelectCells(waveTableView, (RowIndex, "GruntCount"));
            Assert.True(ApplicationCommands.Paste.CanExecute(null, waveTableView.WaveGrid));

            Edit(waveTableView, "GruntCount", "77");

            Assert.False(ApplicationCommands.Paste.CanExecute(null, waveTableView.WaveGrid));
        });
    }

    [Fact]
    public void TheMenuOfAValue_CopiesAndPastesIt_AndShowsAKeyForEveryOption()
    {
        RunOnWindowThread(waveTableView =>
        {
            var waveValueMenu = OpenValueMenu(waveTableView, "ElectrodeType", 1);
            Assert.Equal(["_Copy Value", "_Paste Value"], waveValueMenu.Items.Cast<MenuItem>().Select(menuItem => (string)menuItem.Header));
            Assert.Equal(["Ctrl+C", "Ctrl+V"], waveValueMenu.Items.Cast<MenuItem>().Select(menuItem => menuItem.InputGestureText));
            Assert.False(waveValueMenu.PasteItem.IsEnabled);
            Click(waveValueMenu.CopyItem);

            waveValueMenu = OpenValueMenu(waveTableView, "ElectrodeType", 5);
            Assert.True(waveValueMenu.PasteItem.IsEnabled);
            Click(waveValueMenu.PasteItem);

            Assert.Equal(GetRow(waveTableView, 1)["ElectrodeType"].Text, GetRow(waveTableView, 5)["ElectrodeType"].Text);
        });
    }

    [Fact]
    public void TheMenuOfAValue_SaysWhyANumberCannotBeAnElectrodeType()
    {
        RunOnWindowThread(waveTableView =>
        {
            Click(OpenValueMenu(waveTableView, "GruntCount", 1).CopyItem);

            var waveValueMenu = OpenValueMenu(waveTableView, "ElectrodeType", 1);

            Assert.False(waveValueMenu.PasteItem.IsEnabled);
            Assert.Contains("cannot be pasted into Electrode Type", (string)waveValueMenu.PasteItem.ToolTip);
        });
    }

    [Fact]
    public void TheMenuOfAValue_IsForEverySelectedValue_UnlessItIsOpenedOnAnother()
    {
        RunOnWindowThread(waveTableView =>
        {
            SelectCells(waveTableView, (4, "GruntCount"), (5, "GruntCount"));

            Assert.False(OpenValueMenu(waveTableView, "GruntCount", 5).CopyItem.IsEnabled);
            Assert.Equal(2, waveTableView.WaveGrid.SelectedCells.Count);

            Assert.True(OpenValueMenu(waveTableView, "GruntCount", 7).CopyItem.IsEnabled);
            Assert.Same(GetRow(waveTableView, 7), Assert.Single(waveTableView.WaveGrid.SelectedCells).Item);
        });
    }

    [Theory]
    [InlineData("BerzerkSpeak", "maybe")]
    [InlineData("ElectrodeType", "Bricks")]
    public void AWrongValueThatWasPasted_StillLetsTheOthersBeChanged(string parameterName, string text)
    {
        RunOnWindowThread(waveTableView =>
        {
            GetCell(waveTableView, parameterName).Text = text;
            waveTableView.UpdateLayout();

            Edit(waveTableView, "GruntCount", "77");
            waveTableView.FinishEditing();
            var isNextRowEditable = IsEditable(waveTableView, "GruntCount", RowIndex + 1);

            Assert.Equal("77", GetCell(waveTableView, "GruntCount").Text);
            Assert.Equal(text, GetCell(waveTableView, parameterName).Text);
            Assert.True(isNextRowEditable);
        });
    }

    [Fact]
    public void SelectingEverything_CopiesTheWholeTable()
    {
        var waveRowClipboard = new InMemoryWaveRowClipboard();
        RunOnWindowThread(waveTableView =>
        {
            ApplicationCommands.SelectAll.Execute(null, waveTableView.WaveGrid);
            Click(OpenRowMenu(waveTableView, RowIndex).CopyItem);

            Assert.Equal(waveTableView.WaveGrid.Items.Count + 1, GetFirstColumn(waveRowClipboard).Length);
        }, waveRowClipboard: waveRowClipboard);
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
            Assert.Contains("another table", (string)waveRowMenu.PasteItem.ToolTip);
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
    public void DoubleClickingACheckBox_OnlyChangesTheCheckBox()
    {
        var fakeWaveDialog = new FakeWaveDialog();
        RunOnWindowThread(waveTableView =>
        {
            var gridCell = GetGridCell(waveTableView, "IsBonusWave", RowIndex);
            var checkBox = GetDescendants(gridCell).OfType<CheckBox>().Single();

            Assert.False(IsDoubleClickHandled(gridCell, checkBox));

            Assert.False(fakeWaveDialog.WasShown);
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

    private static TabControl CreateTabControl(IEnumerable<WaveTableView> waveTableViews)
    {
        var tabControl = new TabControl();
        foreach (var waveTableView in waveTableViews)
            tabControl.Items.Add(new TabItem { Content = waveTableView });

        return tabControl;
    }

    /// <summary>Double-clicks a cell, and says whether that did something other than what the grid does by itself.</summary>
    private static bool IsDoubleClickHandled(WaveTableView waveTableView, string parameterName)
    {
        var gridCell = GetGridCell(waveTableView, parameterName, RowIndex);
        return IsDoubleClickHandled(gridCell, gridCell);
    }

    /// <summary>Double-clicks something in a cell, and says whether that did something other than what the grid does by itself.</summary>
    private static bool IsDoubleClickHandled(DataGridCell gridCell, UIElement clickedElement)
    {
        var mouseButtonEventArgs = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = Control.PreviewMouseDoubleClickEvent,
            Source = clickedElement
        };
        gridCell.RaiseEvent(mouseButtonEventArgs);
        return mouseButtonEventArgs.Handled;
    }

    /// <summary>Does what opening the menu on the blank first column does, without putting it on the screen.</summary>
    private static WaveRowMenu OpenRowMenu(WaveTableView waveTableView, int rowIndex)
    {
        var rowHeader = GetRowHeader(waveTableView, rowIndex);
        var waveRowMenu = (WaveRowMenu)rowHeader.ContextMenu!;
        waveRowMenu.PlacementTarget = rowHeader;
        waveRowMenu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent));
        return waveRowMenu;
    }

    /// <summary>Presses the mouse button on the blank first column, and lets it go. Until then the grid takes the next press for part of a drag.</summary>
    private static void ClickRowHeader(WaveTableView waveTableView, int rowIndex)
    {
        var rowHeader = GetRowHeader(waveTableView, rowIndex);
        KeyboardOfThread.Apply();
        rowHeader.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent });
        rowHeader.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseUpEvent });
    }

    /// <summary>Gets a row's cell of the blank first column.</summary>
    private static DataGridRowHeader GetRowHeader(WaveTableView waveTableView, int rowIndex)
    {
        var row = (DataGridRow)waveTableView.WaveGrid.ItemContainerGenerator.ContainerFromIndex(rowIndex);
        return GetDescendants(row).OfType<DataGridRowHeader>().Single();
    }

    private static IEnumerable<DependencyObject> GetDescendants(DependencyObject parent)
    {
        var children = Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent)).Select(i => VisualTreeHelper.GetChild(parent, i));
        return children.SelectMany(child => GetDescendants(child).Prepend(child));
    }

    private static int[] GetSelectedRowIndexes(WaveTableView waveTableView)
    {
        return [.. waveTableView.WaveGrid.SelectedItems.Cast<WaveRowViewModel>().Select(row => row.WaveNumber - 1).Order()];
    }

    private static WaveRowViewModel GetRow(WaveTableView waveTableView, int rowIndex)
    {
        return ((WaveTableViewModel)waveTableView.DataContext).Rows[rowIndex];
    }

    private static string[] GetFirstColumn(InMemoryWaveRowClipboard waveRowClipboard)
    {
        return [.. waveRowClipboard.GetRows()!.Text.TrimEnd().Split(Environment.NewLine).Select(line => line.Split('\t')[0])];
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

    private static bool IsEditable(WaveTableView waveTableView, string parameterName, int rowIndex)
    {
        var column = waveTableView.WaveGrid.Columns[GetColumnIndex(waveTableView, parameterName)];
        waveTableView.WaveGrid.CurrentCell = new DataGridCellInfo(waveTableView.WaveGrid.Items[rowIndex], column);
        return waveTableView.WaveGrid.BeginEdit();
    }

    /// <summary>Selects some cells and nothing else.</summary>
    private static void SelectCells(WaveTableView waveTableView, params (int RowIndex, string ParameterName)[] cells)
    {
        waveTableView.WaveGrid.UnselectAllCells();
        foreach (var (rowIndex, parameterName) in cells)
            waveTableView.WaveGrid.SelectedCells.Add(new DataGridCellInfo(GetRow(waveTableView, rowIndex), waveTableView.WaveGrid.Columns[GetColumnIndex(waveTableView, parameterName)]));
    }

    /// <summary>Does what opening the menu on a value does, without putting it on the screen.</summary>
    private static WaveValueMenu OpenValueMenu(WaveTableView waveTableView, string parameterName, int rowIndex)
    {
        var gridCell = GetGridCell(waveTableView, parameterName, rowIndex);
        var waveValueMenu = (WaveValueMenu)gridCell.ContextMenu!;
        waveValueMenu.PlacementTarget = gridCell;
        waveValueMenu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent));
        return waveValueMenu;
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

    /// <summary>Presses a key in the current cell. As Windows does, it tells the grid first, and then the cell unless the grid has used the key.</summary>
    private static void Press(WaveTableView waveTableView, Key key)
    {
        var target = waveTableView.WaveGrid.CurrentColumn.GetCellContent(waveTableView.WaveGrid.CurrentItem);
        KeyboardOfThread.Apply();
        var keyEventArgs = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(target)!, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        target.RaiseEvent(keyEventArgs);
        if (keyEventArgs.Handled)
            return;

        keyEventArgs.RoutedEvent = Keyboard.KeyDownEvent;
        target.RaiseEvent(keyEventArgs);
    }

    /// <summary>Waits for what the window still has to do, such as loading a control that has just been made.</summary>
    private static void WaitUntilIdle()
    {
        var dispatcherFrame = new DispatcherFrame();
        var dispatcherTimer = new DispatcherTimer(TimeSpan.Zero, DispatcherPriority.ApplicationIdle, (_, _) => dispatcherFrame.Continue = false, Dispatcher.CurrentDispatcher);
        Dispatcher.PushFrame(dispatcherFrame);
        dispatcherTimer.Stop();
    }

    private static WaveCellViewModel GetCell(WaveTableView waveTableView, string parameterName)
    {
        var waveTableViewModel = (WaveTableViewModel)waveTableView.DataContext;
        return waveTableViewModel.Rows[RowIndex].Cells.Single(cell => cell.Name == parameterName);
    }

    /// <summary>Shows a table in a window, off the screen, and does something with it.</summary>
    private static void RunOnWindowThread(Action<WaveTableView> action, string fileName = WaveTableFileNames.Extended, InMemoryWaveRowClipboard? waveRowClipboard = null,
        FakeWaveDialog? fakeWaveDialog = null, List<int>? editedWaveNumbers = null)
    {
        WindowThread.Run(() =>
        {
            var waveTableFolderViewModel = EditorTables.LoadFolder(EditorTables.ShippedFolderPath);
            var waveTableViewModel = waveTableFolderViewModel.WaveTables.Single(waveTable => Path.GetFileName(waveTable.FilePath) == fileName);
            var waveTableView = new WaveTableView(waveTableViewModel, waveRowClipboard ?? new InMemoryWaveRowClipboard(), waveRowViewModel =>
            {
                editedWaveNumbers?.Add(waveRowViewModel.WaveNumber);
                return fakeWaveDialog ?? new FakeWaveDialog();
            });
            var window = new Window { Content = waveTableView, Width = 3000, Height = 600, Left = -10000, ShowInTaskbar = false, ShowActivated = false };
            window.Show();
            action(waveTableView);
            window.Close();
        });
    }
}
