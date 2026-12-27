using System.Windows.Controls;

namespace Robotron2084.LevelEditor;

/// <summary>The menu that a right click on a value opens, to copy it or paste another over the selected ones.</summary>
public sealed class WaveValueMenu : ContextMenu
{
    /// <summary>Makes the menu.</summary>
    public WaveValueMenu()
    {
        Items.Add(CopyItem);
        Items.Add(PasteItem);
        ToolTipService.SetShowOnDisabled(PasteItem, true);
    }

    /// <summary>Copies the selected value.</summary>
    public MenuItem CopyItem { get; } = new() { Header = "_Copy Value", InputGestureText = "Ctrl+C" };

    /// <summary>Pastes the copied value over the selected ones.</summary>
    public MenuItem PasteItem { get; } = new() { Header = "_Paste Value", InputGestureText = "Ctrl+V" };

    /// <summary>Gets the cell the menu was opened on.</summary>
    public DataGridCell GetCell()
    {
        return (DataGridCell)PlacementTarget;
    }

    /// <summary>Lets the copied value be pasted, or says why it cannot be.</summary>
    /// <param name="problem">Why it cannot be pasted, or null when it can.</param>
    public void SetPasteProblem(string? problem)
    {
        PasteItem.IsEnabled = problem is null;
        PasteItem.ToolTip = problem;
    }
}
