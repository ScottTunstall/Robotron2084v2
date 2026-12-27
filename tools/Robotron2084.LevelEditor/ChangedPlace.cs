using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>Where something was undone or redone, so that it can be shown.</summary>
/// <param name="TableIndex">Which tab it is in, from 0.</param>
/// <param name="Row">The first wave that changed, or null when none did, or the whole table was replaced.</param>
/// <param name="ParameterName">The name of the first value that changed in that wave, or null when there is no wave.</param>
public sealed record ChangedPlace(int TableIndex, WaveRowViewModel? Row, string? ParameterName)
{
    /// <summary>Finds what is different between two moments.</summary>
    /// <param name="before">Every tab before.</param>
    /// <param name="after">Every tab after, which is what is on the screen.</param>
    /// <returns>The place, or null when more than one tab is different.</returns>
    public static ChangedPlace? Find(ImmutableArray<WaveTableState> before, ImmutableArray<WaveTableState> after)
    {
        var changedIndexes = Enumerable.Range(0, after.Length).Where(i => !before[i].Content.IsSameAs(after[i].Content)).ToArray();
        if (changedIndexes.Length != 1)
            return null;

        var tableIndex = changedIndexes[0];
        return FindInTable(tableIndex, before[tableIndex], after[tableIndex]);
    }

    private static ChangedPlace FindInTable(int tableIndex, WaveTableState before, WaveTableState after)
    {
        if (before.WaveTable != after.WaveTable || before.Content.HasSameWavesAs(after.Content))
            return new ChangedPlace(tableIndex, null, null);

        var wavesBefore = before.Content.WaveTexts;
        var wavesAfter = after.Content.WaveTexts;
        var rowIndex = Enumerable.Range(0, wavesAfter.Length).First(i => !wavesBefore[i].SequenceEqual(wavesAfter[i]));
        var cellIndex = Enumerable.Range(0, wavesAfter[rowIndex].Length).First(i => wavesBefore[rowIndex][i] != wavesAfter[rowIndex][i]);
        var row = after.WaveTable.Rows[rowIndex];
        return new ChangedPlace(tableIndex, row, row.Cells[cellIndex].Name);
    }
}
