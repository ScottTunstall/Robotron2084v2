using System.Windows;
using System.Windows.Controls;

namespace Robotron2084.LevelEditor;

/// <summary>The menu that a right click on a wave's number opens, to copy the wave or paste another over it.</summary>
public sealed class WaveRowMenu : ContextMenu
{
    /// <summary>Makes the menu.</summary>
    public WaveRowMenu()
    {
        Items.Add(CopyItem);
        Items.Add(PasteItem);
    }

    /// <summary>Copies the wave.</summary>
    public MenuItem CopyItem { get; } = new() { Header = "_Copy row" };

    /// <summary>Pastes the copied wave over this one.</summary>
    public MenuItem PasteItem { get; } = new() { Header = "_Paste row" };

    /// <summary>Gets the wave the menu was opened on.</summary>
    public WaveRowViewModel GetRow()
    {
        var cell = (FrameworkElement)PlacementTarget;
        return (WaveRowViewModel)cell.DataContext;
    }
}
