using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>The CLASSIC wave table on the screen.</summary>
public sealed class ClassicWaveTableViewModel : WaveTableViewModel
{
    private static readonly WaveRowType RowType = WaveRowType.Create<ClassicWaveTableRow>(wave => wave.GetProblems(), ClassicWaveLimits.Get, [], []);

    private ClassicWaveTableViewModel(string title, string filePath, ClassicWaves classicWaves)
        : base(title, filePath, RowType, [.. classicWaves.Waves.Select(wave => new WaveRowViewModel(RowType, wave.WaveNumber, wave))], classicWaves.RepeatedCount)
    {
    }

    /// <summary>Loads the table.</summary>
    /// <param name="title">Which games play the waves.</param>
    /// <param name="filePath">The file.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public static ClassicWaveTableViewModel Load(string title, string filePath)
    {
        return new ClassicWaveTableViewModel(title, filePath, WaveTableFile.Load<ClassicWaves>(filePath));
    }

    /// <inheritdoc />
    protected override void WriteFile()
    {
        var classicWaves = new ClassicWaves([.. Rows.Select(row => (ClassicWaveTableRow)row.GetWave()!)], (int)RepeatedCount.GetValue()!);
        WaveTableFile.Save(FilePath, classicWaves);
    }
}
