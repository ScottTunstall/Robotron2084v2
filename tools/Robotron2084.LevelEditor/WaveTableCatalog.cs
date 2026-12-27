using System.Collections.Immutable;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor;

/// <summary>The wave tables that the editor can edit. A new one is added here, and nowhere else in the editor.</summary>
public static class WaveTableCatalog
{
    /// <summary>The tables the game can play, in the order of their tabs.</summary>
    public static readonly ImmutableArray<WaveTableDefinition> PlayableTables =
    [
        new("CLASSIC: one player / two player alternate", WaveTableFileNames.Classic, ClassicWaveTableViewModel.Load),
        new("EXTENDED: one player / two player alternate", WaveTableFileNames.Extended, ExtendedWaveTableViewModel.Load),
        new("EXTENDED: two player simultaneous", WaveTableFileNames.TwoPlayerSimultaneousExtended, ExtendedWaveTableViewModel.Load)
    ];
}
