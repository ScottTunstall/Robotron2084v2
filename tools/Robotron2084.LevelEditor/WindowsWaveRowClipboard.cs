using System.Runtime.InteropServices;
using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Keeps copied waves on the Windows clipboard.</summary>
/// <remarks>They are there twice: as text, for a spreadsheet, and in a format of the editor's own, which also says which table they are from.</remarks>
public sealed class WindowsWaveRowClipboard : IWaveRowClipboard
{
    private const string WaveRowsFormat = "Robotron2084.LevelEditor.WaveRows";

    /// <inheritdoc />
    /// <remarks>There is nothing to be had while another program is using the clipboard.</remarks>
    public CopiedWaveRows? GetRows()
    {
        try
        {
            if (Clipboard.TryGetData<CopiedWaveRows>(WaveRowsFormat, out var copiedWaveRows))
                return copiedWaveRows;

            return GetSpreadsheetRows();
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public void SetRows(CopiedWaveRows copiedWaveRows)
    {
        var dataObject = new DataObject();
        dataObject.SetDataAsJson(WaveRowsFormat, copiedWaveRows);
        dataObject.SetText(copiedWaveRows.Text);
        Clipboard.SetDataObject(dataObject, true);
    }

    /// <summary>Gets the text on the clipboard, which may be from a spreadsheet or from anywhere else.</summary>
    private static CopiedWaveRows? GetSpreadsheetRows()
    {
        if (!Clipboard.ContainsText())
            return null;

        return new CopiedWaveRows(Clipboard.GetText(), null);
    }
}
