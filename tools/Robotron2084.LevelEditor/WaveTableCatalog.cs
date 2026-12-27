using System.Collections.Immutable;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>The wave tables that the editor can edit. A new one is added here, and nowhere else in the editor.</summary>
public static class WaveTableCatalog
{
    /// <summary>The tables the game can play, in the order of their tabs.</summary>
    public static readonly ImmutableArray<WaveTableDefinition> PlayableTables =
    [
        new(new WaveTableNames("CLASSIC: one player / two player alternate", "_Classic Mode", WaveTableFileNames.Classic),
            ClassicWaveTableDefaults.Table, ClassicWaveTableViewModel.Load),
        new(new WaveTableNames("EXTENDED: one player / two player alternate", "_Extended Mode (Single Player)", WaveTableFileNames.Extended),
            ExtendedWaveTableDefaults.Table, ExtendedWaveTableViewModel.Load),
        new(new WaveTableNames("EXTENDED: two player simultaneous", "Extended Mode (_Two Player Simultaneous)", WaveTableFileNames.TwoPlayerSimultaneousExtended),
            TwoPlayerSimultaneousExtendedWaveTableDefaults.Table, ExtendedWaveTableViewModel.Load)
    ];
}
