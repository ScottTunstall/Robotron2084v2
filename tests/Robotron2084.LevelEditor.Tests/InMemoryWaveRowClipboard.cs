namespace Robotron2084.LevelEditor.Tests;

/// <summary>Keeps copied waves without touching the clipboard of whoever is running the tests.</summary>
public sealed class InMemoryWaveRowClipboard : IWaveRowClipboard
{
    private CopiedWaveRows? _copiedWaveRows;

    public CopiedWaveRows? GetRows()
    {
        return _copiedWaveRows;
    }

    public void SetRows(CopiedWaveRows copiedWaveRows)
    {
        _copiedWaveRows = copiedWaveRows;
    }
}
