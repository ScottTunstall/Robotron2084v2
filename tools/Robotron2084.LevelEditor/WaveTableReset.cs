using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>A choice of wave tables to put back to the waves they come with.</summary>
/// <param name="menuText">The choice's name in a menu. There is an underscore before the letter that is its key.</param>
/// <param name="waveTableDefinitions">The tables.</param>
public sealed class WaveTableReset(string menuText, ImmutableArray<WaveTableDefinition> waveTableDefinitions)
{
    /// <summary>The choice's name in a menu. There is an underscore before the letter that is its key.</summary>
    public string MenuText => menuText;

    /// <summary>The tables.</summary>
    public ImmutableArray<WaveTableDefinition> WaveTableDefinitions => waveTableDefinitions;

    /// <summary>Gets what to ask before the tables are put back: what will happen, and whether to go on.</summary>
    /// <param name="folderPath">The folder their files are in.</param>
    public string GetQuestion(string folderPath)
    {
        string[] lines =
        [
            "The waves of these games will be put back to their default values, and saved straight away:",
            .. waveTableDefinitions.Select(waveTableDefinition => $"    {waveTableDefinition.Names.Title}"),
            "",
            $"The files are in {folderPath}.",
            "",
            "Every change made to these waves will be lost, whether it has been saved or not.",
            "Until you close the editor or load a folder, Edit > Undo brings them back, and File > Save then saves them.",
            "",
            "Are you sure?"
        ];
        return string.Join(Environment.NewLine, lines);
    }
}
