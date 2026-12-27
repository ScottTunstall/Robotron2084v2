namespace Robotron2084.LevelEditor;

/// <summary>A tab at one moment: the table it showed, and what was in it.</summary>
/// <param name="WaveTable">The table. Putting a table back to its default waves gives its tab a new one.</param>
/// <param name="Content">What was in the table.</param>
public sealed record WaveTableState(WaveTableViewModel WaveTable, WaveTableContent Content);
