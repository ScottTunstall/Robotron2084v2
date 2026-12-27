using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Robotron2084.LevelEditor;

/// <summary>The menu that a right click on the blank first column opens, to copy the selected waves or paste others over them.</summary>
public sealed class WaveRowMenu : ContextMenu
{
    /// <summary>Makes the menu.</summary>
    public WaveRowMenu()
    {
        Items.Add(CopyItem);
        Items.Add(PasteItem);
        ToolTipService.SetShowOnDisabled(PasteItem, true);
    }

    /// <summary>Copies the selected waves.</summary>
    public MenuItem CopyItem { get; } = new() { Header = "_Copy Row", InputGestureText = "Ctrl+C" };

    /// <summary>Pastes the copied waves over the selected ones.</summary>
    public MenuItem PasteItem { get; } = new() { Header = "_Paste Row", InputGestureText = "Ctrl+V" };

    /// <summary>Gets the wave the menu was opened on.</summary>
    public WaveRowViewModel GetRow()
    {
        var rowHeader = (DataGridRowHeader)PlacementTarget;
        return (WaveRowViewModel)rowHeader.DataContext;
    }

    /// <summary>Lets the copied waves be pasted, or says why they cannot be.</summary>
    /// <param name="problem">Why they cannot be pasted, or null when they can.</param>
    public void SetPasteProblem(string? problem)
    {
        PasteItem.IsEnabled = problem is null;
        PasteItem.ToolTip = problem;
    }
}
