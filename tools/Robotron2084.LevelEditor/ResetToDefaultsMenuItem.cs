using System.Collections.Immutable;
using System.Windows.Controls;

namespace Robotron2084.LevelEditor;

/// <summary>The part of the File menu that puts wave tables back to the waves they come with: all of them, or one at a time.</summary>
public sealed class ResetToDefaultsMenuItem : MenuItem
{
    /// <summary>Makes the menu, with no tables in it.</summary>
    public ResetToDefaultsMenuItem()
    {
        Header = "Reset To _Defaults";
    }

    /// <summary>Raised when a choice is picked. Nothing has been put back yet.</summary>
    public event EventHandler<WaveTableReset>? ResetPicked;

    /// <summary>Lists some tables, after a choice for all of them.</summary>
    /// <param name="waveTableDefinitions">The tables.</param>
    public void SetTables(ImmutableArray<WaveTableDefinition> waveTableDefinitions)
    {
        Items.Clear();
        Items.Add(CreateItem(new WaveTableReset("_All", waveTableDefinitions)));
        foreach (var waveTableDefinition in waveTableDefinitions)
            Items.Add(CreateItem(new WaveTableReset(waveTableDefinition.Names.MenuText, [waveTableDefinition])));
    }

    private MenuItem CreateItem(WaveTableReset waveTableReset)
    {
        var menuItem = new MenuItem { Header = waveTableReset.MenuText };
        menuItem.Click += (_, _) => ResetPicked?.Invoke(this, waveTableReset);
        return menuItem;
    }
}
