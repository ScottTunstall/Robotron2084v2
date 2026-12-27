using System.Windows;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Keeps what is copied without touching the clipboard of whoever is running the tests. It keeps it in the same way as the real one.</summary>
public sealed class InMemoryWaveRowClipboard : IWaveRowClipboard
{
    private IDataObject? _dataObject;

    public CopiedWaveRows? GetRows()
    {
        return _dataObject is null ? null : WaveRowsDataObject.GetRows(_dataObject);
    }

    public void SetRows(CopiedWaveRows copiedWaveRows)
    {
        _dataObject = WaveRowsDataObject.Create(copiedWaveRows);
    }

    public CopiedWaveValue? GetValue()
    {
        return _dataObject is null ? null : WaveRowsDataObject.GetValue(_dataObject);
    }

    public void SetValue(CopiedWaveValue copiedWaveValue)
    {
        _dataObject = WaveRowsDataObject.Create(copiedWaveValue);
    }
}
