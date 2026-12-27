namespace Robotron2084.LevelEditor;

/// <summary>A table's waves as the game reads them, ready to be saved.</summary>
/// <param name="FilePath">The file they go in.</param>
/// <param name="Waves">The waves: a <see cref="Robotron2084.Waves.ClassicWaves" /> or an <see cref="Robotron2084.Waves.ExtendedWaves" />.</param>
public sealed record WavesToSave(string FilePath, object Waves);
