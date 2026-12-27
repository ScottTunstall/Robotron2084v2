namespace Robotron2084.LevelEditor;

/// <summary>What a wave table is called.</summary>
/// <param name="Title">Which games play the waves, for its tab.</param>
/// <param name="MenuText">Its name in a menu. There is an underscore before the letter that is its key.</param>
/// <param name="FileName">The name of its file.</param>
public sealed record WaveTableNames(string Title, string MenuText, string FileName);
