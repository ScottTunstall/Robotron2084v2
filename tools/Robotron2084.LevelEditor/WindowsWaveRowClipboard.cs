using System.Runtime.InteropServices;
using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Keeps copied waves on the Windows clipboard, as a <see cref="WaveRowsDataObject" />.</summary>
public sealed class WindowsWaveRowClipboard : IWaveRowClipboard
{
    /// <inheritdoc />
    /// <remarks>There is nothing to be had while another program is using the clipboard.</remarks>
    public CopiedWaveRows? GetRows()
    {
        try
        {
            if (Clipboard.GetDataObject() is { } dataObject)
                return WaveRowsDataObject.GetRows(dataObject);

            return null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public void SetRows(CopiedWaveRows copiedWaveRows)
    {
        Clipboard.SetDataObject(WaveRowsDataObject.Create(copiedWaveRows), true);
    }
}
