namespace Robotron2084.LevelEditor;

/// <summary>One copied value, to paste over others.</summary>
/// <param name="Text">The value as it is on the screen.</param>
/// <param name="FilePath">The file of the table it was copied from, or null when it is from another program.</param>
public sealed record CopiedWaveValue(string Text, string? FilePath);
