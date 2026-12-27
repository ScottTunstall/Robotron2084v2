using System.Runtime.InteropServices;
using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Keeps copied waves, or one copied value, on the Windows clipboard, as a <see cref="WaveRowsDataObject" />.</summary>
public sealed class WindowsWaveRowClipboard : IWaveRowClipboard
{
    /// <inheritdoc />
    /// <remarks>There is nothing to be had while another program is using the clipboard.</remarks>
    public CopiedWaveRows? GetRows()
    {
        return Get(WaveRowsDataObject.GetRows);
    }

    /// <inheritdoc />
    public void SetRows(CopiedWaveRows copiedWaveRows)
    {
        Clipboard.SetDataObject(WaveRowsDataObject.Create(copiedWaveRows), true);
    }

    /// <inheritdoc />
    /// <remarks>There is nothing to be had while another program is using the clipboard.</remarks>
    public CopiedWaveValue? GetValue()
    {
        return Get(WaveRowsDataObject.GetValue);
    }

    /// <inheritdoc />
    public void SetValue(CopiedWaveValue copiedWaveValue)
    {
        Clipboard.SetDataObject(WaveRowsDataObject.Create(copiedWaveValue), true);
    }

    private static TCopied? Get<TCopied>(Func<IDataObject, TCopied?> read)
        where TCopied : class
    {
        try
        {
            if (Clipboard.GetDataObject() is { } dataObject)
                return read(dataObject);

            return null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }
}
