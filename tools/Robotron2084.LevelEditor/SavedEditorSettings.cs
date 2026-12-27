namespace Robotron2084.LevelEditor;

/// <summary>What is in the editor's settings file.</summary>
/// <param name="RecentFolders">The folders that were loaded last, with the latest first, or null when the file does not say.</param>
public sealed record SavedEditorSettings(IReadOnlyList<string?>? RecentFolders);
