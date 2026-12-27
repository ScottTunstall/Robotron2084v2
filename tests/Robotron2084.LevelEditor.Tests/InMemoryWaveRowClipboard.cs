namespace Robotron2084.LevelEditor.Tests;

/// <summary>Keeps a copied wave without touching the clipboard of whoever is running the tests.</summary>
public sealed class InMemoryWaveRowClipboard : IWaveRowClipboard
{
    private CopiedWaveRow? _copiedWaveRow;

    public CopiedWaveRow? GetRow()
    {
        return _copiedWaveRow;
    }

    public void SetRow(CopiedWaveRow copiedWaveRow)
    {
        _copiedWaveRow = copiedWaveRow;
    }
}
