using System.Collections.Immutable;
using System.Windows;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>One value can be copied over others of the same kind in its own table, and over nothing else.</summary>
public sealed class CopiedValueTests
{
    private const string NumberName = "GruntCount";
    private const string ElectrodeTypeName = "ElectrodeType";
    private const string SwitchName = "IsBonusWave";
    private const string TimeLimitName = "TimeLimitInSeconds";

    private readonly WaveTableFolderViewModel _waveTableFolderViewModel = EditorTables.LoadFolder(EditorTables.ShippedFolderPath);

    [Theory]
    [InlineData(0, NumberName, "BrainFireDelay")]
    [InlineData(0, ElectrodeTypeName, ElectrodeTypeName)]
    [InlineData(1, NumberName, NumberName)]
    [InlineData(1, "WaveNumber", NumberName)]
    [InlineData(1, "BerzerkSpeak", SwitchName)]
    [InlineData(2, ElectrodeTypeName, ElectrodeTypeName)]
    public void AValue_CanBePastedOverAnotherOfItsKind(int tableIndex, string copiedName, string pastedName)
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[tableIndex];
        var copiedCell = waveTable.Rows[4][copiedName];
        var pastedCell = waveTable.Rows[8][pastedName];

        waveTable.Paste(waveTable.CreateCopy(copiedCell), [pastedCell]);

        Assert.Equal(copiedCell.Text, pastedCell.Text);
    }

    [Theory]
    [InlineData(0, NumberName, ElectrodeTypeName)]
    [InlineData(0, ElectrodeTypeName, NumberName)]
    [InlineData(1, NumberName, ElectrodeTypeName)]
    [InlineData(1, ElectrodeTypeName, NumberName)]
    [InlineData(1, NumberName, SwitchName)]
    [InlineData(1, SwitchName, NumberName)]
    [InlineData(1, SwitchName, ElectrodeTypeName)]
    [InlineData(1, ElectrodeTypeName, SwitchName)]
    [InlineData(2, NumberName, ElectrodeTypeName)]
    public void AValue_CannotBePastedOverAnotherKind(int tableIndex, string copiedName, string pastedName)
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[tableIndex];

        AssertCannotBePasted(waveTable, waveTable.CreateCopy(waveTable.Rows[4][copiedName]), "cannot be pasted into", waveTable.Rows[8][pastedName]);
    }

    [Fact]
    public void ANumberFromAnotherProgram_IsNotAnElectrodeType_EvenIfThereIsOneInThatPlace()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        AssertCannotBePasted(waveTable, new CopiedWaveValue("3", null), "\"3\" cannot be pasted into Electrode Type, which must be one of Star, Snowflake", waveTable.Rows[0][ElectrodeTypeName]);
    }

    [Fact]
    public void IfOneOfTheSelectedValuesIsOfAnotherKind_NoneAreChanged()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        AssertCannotBePasted(waveTable, new CopiedWaveValue("9", null), "Electrode Type", waveTable.Rows[0][NumberName], waveTable.Rows[0][ElectrodeTypeName]);
    }

    [Fact]
    public void AWavesNumber_AndAValueThatIsGrey_CannotBeChanged()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        AssertCannotBePasted(waveTable, new CopiedWaveValue("9", null), "wave's number cannot be changed", waveTable.Rows[0]["WaveNumber"]);
        AssertCannotBePasted(waveTable, new CopiedWaveValue("9", null), "Time Limit In Seconds cannot be changed while it is grey", waveTable.Rows[0][TimeLimitName]);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public void AValueFromAnotherTable_CannotBePasted(int copiedTableIndex, int pastedTableIndex)
    {
        var copiedTable = _waveTableFolderViewModel.WaveTables[copiedTableIndex];
        var pastedTable = _waveTableFolderViewModel.WaveTables[pastedTableIndex];

        AssertCannotBePasted(pastedTable, copiedTable.CreateCopy(copiedTable.Rows[4][NumberName]), "from another table", pastedTable.Rows[8][NumberName]);
    }

    [Theory]
    [InlineData(NumberName, " 12 \r\n", "12")]
    [InlineData(SwitchName, "TRUE\r\n", "True")]
    [InlineData(ElectrodeTypeName, "spiral", "Spiral")]
    public void AValueFromASpreadsheet_CanBePasted(string pastedName, string text, string expectedText)
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        waveTable.Paste(new CopiedWaveValue(text, null), [waveTable.Rows[0][pastedName]]);

        Assert.Equal(expectedText, waveTable.Rows[0][pastedName].Text);
        Assert.Null(waveTable.Rows[0][pastedName].GetProblem());
    }

    [Theory]
    [InlineData(null, "no copied value")]
    [InlineData(" \r\n", "no copied value")]
    [InlineData("12\t13", "More than one value")]
    [InlineData("12\r\n13", "More than one value")]
    public void NothingOrSeveralValues_CannotBePasted(string? text, string problem)
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        AssertCannotBePasted(waveTable, text is null ? null : new CopiedWaveValue(text, null), problem, waveTable.Rows[0][NumberName]);
    }

    [Fact]
    public void ANumberThatIsTooBig_IsPasted_AndMarked()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];

        waveTable.Paste(new CopiedWaveValue("900", null), [waveTable.Rows[0][NumberName]]);

        Assert.True(waveTable.Rows[0][NumberName].HasErrors);
        Assert.NotEmpty(waveTable.Problems);
    }

    [Fact]
    public void PastingOverSeveralValues_IsOneChangeToUndo()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];
        ImmutableArray<WaveCellViewModel> cells = [waveTable.Rows[0][NumberName], waveTable.Rows[5][NumberName], waveTable.Rows[5]["HulkCount"]];
        var textsBefore = cells.Select(cell => cell.Text).ToArray();

        waveTable.Paste(new CopiedWaveValue("33", null), cells);
        Assert.All(cells, cell => Assert.Equal("33", cell.Text));

        _waveTableFolderViewModel.Undo();
        Assert.Equal(textsBefore, cells.Select(cell => cell.Text));
        Assert.False(_waveTableFolderViewModel.CanUndo);
    }

    [Fact]
    public void TheClipboard_HoldsAValue_ForTheEditorAndForOtherPrograms()
    {
        CopiedWaveValue copiedWaveValue = new("Spiral", @"C:\Waves\ClassicWaveTable.json");

        var dataObject = WaveRowsDataObject.Create(copiedWaveValue);

        Assert.Equal(copiedWaveValue, WaveRowsDataObject.GetValue(dataObject));
        Assert.Equal("Spiral", dataObject.GetData(DataFormats.UnicodeText));
    }

    [Fact]
    public void CopiedRows_AreNotAValue_AndAValueIsNotRows()
    {
        var waveTable = _waveTableFolderViewModel.WaveTables[1];
        var copiedRows = WaveRowsDataObject.GetValue(WaveRowsDataObject.Create(waveTable.CreateCopy([waveTable.Rows[4]])));
        var copiedValue = WaveRowsDataObject.GetRows(WaveRowsDataObject.Create(waveTable.CreateCopy(waveTable.Rows[4][NumberName])));

        AssertCannotBePasted(waveTable, copiedRows, "More than one value", waveTable.Rows[8][NumberName]);
        Assert.Contains("Only one value was copied", waveTable.GetPasteProblem(copiedValue, [waveTable.Rows[8]]));
    }

    private static void AssertCannotBePasted(WaveTableViewModel waveTable, CopiedWaveValue? copiedWaveValue, string problem, params ImmutableArray<WaveCellViewModel> cells)
    {
        var before = waveTable.Content;

        Assert.Contains(problem, waveTable.GetPasteProblem(copiedWaveValue, cells));
        Assert.Throws<InvalidOperationException>(() => waveTable.Paste(copiedWaveValue!, cells));
        Assert.Same(before, waveTable.Content);
    }
}
