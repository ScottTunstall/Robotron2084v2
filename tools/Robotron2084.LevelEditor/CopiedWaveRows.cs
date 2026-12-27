namespace Robotron2084.LevelEditor;

/// <summary>Copied waves, to paste over others.</summary>
/// <param name="Text">The waves as a spreadsheet has them (<see cref="WaveSpreadsheetText" />).</param>
/// <param name="FilePath">The file of the table they were copied from, or null when they are from a spreadsheet.</param>
public sealed record CopiedWaveRows(string Text, string? FilePath);
