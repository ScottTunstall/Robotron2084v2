using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>An EXTENDED wave table on the screen.</summary>
public sealed class ExtendedWaveTableViewModel : WaveTableViewModel
{
    private static readonly WaveRowType RowType = WaveRowType.Create<ExtendedWaveTableRow>(
        wave => wave.GetProblems(),
        ExtendedWaveLimits.Get,
        ExtendedWaveTexts.Find,
        [
            nameof(ExtendedWaveTableRow.WaveNumber), nameof(ExtendedWaveTableRow.ElectrodeType), nameof(ExtendedWaveTableRow.IsSpecialWave), nameof(ExtendedWaveTableRow.IsBonusWave),
            nameof(ExtendedWaveTableRow.TimeLimitInSeconds)
        ],
        [new WaveParameterSwitch(nameof(ExtendedWaveTableRow.IsBonusWave), nameof(ExtendedWaveTableRow.TimeLimitInSeconds), "0")]);

    private ExtendedWaveTableViewModel(string title, string filePath, ExtendedWaves extendedWaves)
        : base(title, filePath, RowType, [.. extendedWaves.Waves.Select(wave => new WaveRowViewModel(RowType, wave.WaveNumber, wave))], extendedWaves.RepeatedCount)
    {
    }

    /// <summary>Loads a table.</summary>
    /// <param name="waveTableRepository">Where from.</param>
    /// <param name="title">Which games play the waves.</param>
    /// <param name="filePath">The file.</param>
    /// <exception cref="PersistenceException">The file cannot be read, or the game would not accept it.</exception>
    public static ExtendedWaveTableViewModel Load(IWaveTableRepository waveTableRepository, string title, string filePath)
    {
        return new ExtendedWaveTableViewModel(title, filePath, waveTableRepository.Load<ExtendedWaves>(filePath));
    }

    /// <inheritdoc />
    public override IWaveDialog CreateDialog(WaveRowViewModel waveRowViewModel)
    {
        return new ExtendedWaveDialog(waveRowViewModel);
    }

    /// <inheritdoc />
    protected override object CreateWaves()
    {
        return new ExtendedWaves([.. Rows.Select(row => (ExtendedWaveTableRow)row.GetWave()!)], (int)RepeatedCount.GetValue()!);
    }
}
