using System.Runtime.InteropServices;
using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Keeps a copied wave on the Windows clipboard.</summary>
/// <remarks>It is there twice: in a format of the editor's own, which is the one that is pasted, and as text with tabs, for a spreadsheet.</remarks>
public sealed class WindowsWaveRowClipboard : IWaveRowClipboard
{
    private const string WaveRowFormat = "Robotron2084.LevelEditor.WaveRow";

    /// <inheritdoc />
    /// <remarks>There is none while another program is using the clipboard.</remarks>
    public CopiedWaveRow? GetRow()
    {
        try
        {
            Clipboard.TryGetData<CopiedWaveRow>(WaveRowFormat, out var copiedWaveRow);
            return copiedWaveRow;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public void SetRow(CopiedWaveRow copiedWaveRow)
    {
        var dataObject = new DataObject();
        dataObject.SetDataAsJson(WaveRowFormat, copiedWaveRow);
        dataObject.SetText(string.Join('\t', copiedWaveRow.Texts));
        Clipboard.SetDataObject(dataObject, true);
    }
}
