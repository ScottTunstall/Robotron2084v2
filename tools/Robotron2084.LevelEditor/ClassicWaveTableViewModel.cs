using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>The CLASSIC wave table on the screen.</summary>
public sealed class ClassicWaveTableViewModel : WaveTableViewModel
{
    private static readonly WaveRowType RowType = WaveRowType.Create<ClassicWaveTableRow>(
        wave => wave.GetProblems(),
        ClassicWaveLimits.Get,
        ClassicWaveTexts.Find,
        [nameof(ClassicWaveTableRow.WaveNumber), nameof(ClassicWaveTableRow.ElectrodeType)],
        []);

    private ClassicWaveTableViewModel(string title, string filePath, ClassicWaves classicWaves)
        : base(title, filePath, RowType, [.. classicWaves.Waves.Select(wave => new WaveRowViewModel(RowType, wave.WaveNumber, wave))], classicWaves.RepeatedCount)
    {
    }

    /// <summary>Loads the table.</summary>
    /// <param name="waveTableRepository">Where from.</param>
    /// <param name="title">Which games play the waves.</param>
    /// <param name="filePath">The file.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public static ClassicWaveTableViewModel Load(IWaveTableRepository waveTableRepository, string title, string filePath)
    {
        return new ClassicWaveTableViewModel(title, filePath, waveTableRepository.Load<ClassicWaves>(filePath));
    }

    /// <inheritdoc />
    public override IWaveDialog CreateDialog(WaveRowViewModel waveRowViewModel)
    {
        return new ClassicWaveDialog(waveRowViewModel);
    }

    /// <inheritdoc />
    protected override object CreateWaves()
    {
        return new ClassicWaves([.. Rows.Select(row => (ClassicWaveTableRow)row.GetWave()!)], (int)RepeatedCount.GetValue()!);
    }
}
