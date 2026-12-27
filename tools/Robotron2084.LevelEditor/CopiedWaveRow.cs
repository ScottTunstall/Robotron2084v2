using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>A copy of one wave, to paste over another in the same table.</summary>
/// <param name="FilePath">The file of the table it was copied from.</param>
/// <param name="ParameterNames">The names of its values, in the order the grid shows them.</param>
/// <param name="Texts">Its values, one for each name, as the text the grid shows.</param>
public sealed record CopiedWaveRow(string FilePath, ImmutableArray<string> ParameterNames, ImmutableArray<string> Texts);
