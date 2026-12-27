using System.IO;
using System.Text;
using System.Windows;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Copied waves survive the clipboard, a spreadsheet's text is taken, and damaged data is refused. The real clipboard is not touched.</summary>
public sealed class WaveRowsDataObjectTests
{
    private static readonly CopiedWaveRows CopiedWaveRows = new("Wave Number\r\n5\r\n", @"C:\Waves\ExtendedWaveTable.json");

    [Fact]
    public void CopiedWaves_ComeBackWithTheirTable_AndAreTextForASpreadsheet()
    {
        var dataObject = WaveRowsDataObject.Create(CopiedWaveRows);

        Assert.Equal(CopiedWaveRows, WaveRowsDataObject.GetRows(dataObject));
        Assert.Equal(CopiedWaveRows.Text, dataObject.GetText());
    }

    [Fact]
    public void ASpreadsheetsText_IsTaken_WithNoTable()
    {
        Assert.Equal(new CopiedWaveRows("text", null), WaveRowsDataObject.GetRows(new DataObject(DataFormats.UnicodeText, "text")));
    }

    [Fact]
    public void NothingUseful_IsNothing()
    {
        Assert.Null(WaveRowsDataObject.GetRows(new DataObject()));
        Assert.Null(WaveRowsDataObject.GetRows(new DataObject(DataFormats.FileDrop, new[] { @"C:\file.txt" })));
    }

    public static TheoryData<string> DamagedPayloads => ["rubbish", "bytes", "another type", "no text", "no table"];

    [Theory]
    [MemberData(nameof(DamagedPayloads))]
    public void DamagedData_IsNothing_EvenWithGoodTextBesideIt(string payloadName)
    {
        var dataObject = new DataObject();
        dataObject.SetText(CopiedWaveRows.Text);
        SetDamagedPayload(dataObject, payloadName);

        Assert.Null(WaveRowsDataObject.GetRows(dataObject));
    }

    private static void SetDamagedPayload(DataObject dataObject, string payloadName)
    {
        const string format = WaveRowsDataObject.WaveRowsFormat;
        switch (payloadName)
        {
            case "rubbish":
                dataObject.SetData(format, "rubbish");
                break;
            case "bytes":
                dataObject.SetData(format, new MemoryStream(Encoding.UTF8.GetBytes("{ not JSON")));
                break;
            case "another type":
                dataObject.SetDataAsJson(format, new WaveParameterSwitch("a", "b", "c"));
                break;
            case "no text":
                dataObject.SetDataAsJson(format, new CopiedWaveRows(null!, "path"));
                break;
            case "no table":
                dataObject.SetDataAsJson(format, new CopiedWaveRows("text", null));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(payloadName));
        }
    }
}
