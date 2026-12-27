using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Robotron2084.LevelEditor;

/// <summary>The menu that a right click on the blank first column opens, to edit a wave, copy the selected ones or paste others over them.</summary>
/// <remarks>The letter that is underlined picks an option while the menu is open. The key beside it works without the menu, on the selected rows.</remarks>
public sealed class WaveRowMenu : ContextMenu
{
    /// <summary>Makes the menu.</summary>
    public WaveRowMenu()
    {
        Items.Add(EditItem);
        Items.Add(CopyItem);
        Items.Add(PasteItem);
        ToolTipService.SetShowOnDisabled(PasteItem, true);
    }

    /// <summary>Opens the dialog of the wave the menu was opened on. It is bold, because a double click on the blank column does the same.</summary>
    public MenuItem EditItem { get; } = new() { Header = "_Edit Row", InputGestureText = "F2", FontWeight = FontWeights.Bold };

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
