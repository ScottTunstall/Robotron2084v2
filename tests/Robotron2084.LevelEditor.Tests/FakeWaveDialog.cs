using System.Windows;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Notes what is asked of a wave's dialog, and shows nothing.</summary>
public sealed class FakeWaveDialog : IWaveDialog
{
    public const string MissingValueName = "BerzerkRobotCount";

    public Window Owner { get; set; } = null!;

    public string? SelectedValueName { get; private set; }

    public bool WasShown { get; private set; }

    public bool WasClosed { get; private set; }

    public bool HasValue(string parameterName)
    {
        return parameterName is not (MissingValueName or "WaveNumber");
    }

    public void SelectValue(string parameterName)
    {
        SelectedValueName = parameterName;
    }

    public bool? ShowDialog()
    {
        WasShown = true;
        return true;
    }

    public void Close()
    {
        WasClosed = true;
    }
}
