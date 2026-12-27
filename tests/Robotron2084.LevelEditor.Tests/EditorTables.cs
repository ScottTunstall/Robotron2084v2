using System.IO;
using Robotron2084.Waves;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Loads and saves tables as the editor does.</summary>
public static class EditorTables
{
    /// <summary>The folder of tables that come with the game.</summary>
    public static readonly string ShippedFolderPath = Path.Combine(AppContext.BaseDirectory, "Waves");

    /// <summary>Loads every table in a folder.</summary>
    public static WaveTableFolderViewModel LoadFolder(string folderPath)
    {
        return WaveTableFolderViewModel.Load(folderPath, WaveTableCatalog.PlayableTables, new WaveTableRepository());
    }

    /// <summary>Loads a CLASSIC table by itself.</summary>
    public static ClassicWaveTableViewModel LoadClassic(string filePath)
    {
        return ClassicWaveTableViewModel.Load(new WaveTableRepository(), "CLASSIC", filePath);
    }

    /// <summary>Loads an EXTENDED table by itself.</summary>
    public static ExtendedWaveTableViewModel LoadExtended(string filePath)
    {
        return ExtendedWaveTableViewModel.Load(new WaveTableRepository(), "EXTENDED", filePath);
    }

    /// <summary>Saves a table by itself.</summary>
    public static void Save(WaveTableViewModel waveTableViewModel)
    {
        var wavesToSave = waveTableViewModel.CreateWavesToSave();
        WaveTableFile.Save(wavesToSave.FilePath, wavesToSave.Waves);
        waveTableViewModel.MarkAsSaved();
    }
}
