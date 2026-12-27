using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Puts copied waves, or one copied value, into what the Windows clipboard holds, and gets them out again.</summary>
/// <remarks>They are there twice: as text, for a spreadsheet, and in a format of the editor's own, which also says which table they are from.</remarks>
public static class WaveRowsDataObject
{
    /// <summary>The name of the editor's own format.</summary>
    public const string WaveRowsFormat = "Robotron2084.LevelEditor.WaveRows";

    /// <summary>The name of the editor's own format for one value.</summary>
    public const string WaveValueFormat = "Robotron2084.LevelEditor.WaveValue";

    /// <summary>Makes what goes on the clipboard.</summary>
    /// <param name="copiedWaveRows">The waves.</param>
    public static DataObject Create(CopiedWaveRows copiedWaveRows)
    {
        var dataObject = new DataObject();
        dataObject.SetDataAsJson(WaveRowsFormat, copiedWaveRows);
        dataObject.SetText(copiedWaveRows.Text);
        return dataObject;
    }

    /// <summary>Makes what goes on the clipboard for one value.</summary>
    /// <param name="copiedWaveValue">The value.</param>
    public static DataObject Create(CopiedWaveValue copiedWaveValue)
    {
        var dataObject = new DataObject();
        dataObject.SetDataAsJson(WaveValueFormat, copiedWaveValue);
        dataObject.SetText(copiedWaveValue.Text);
        return dataObject;
    }

    /// <summary>Gets one value from what is on the clipboard.</summary>
    /// <param name="dataObject">What is on the clipboard.</param>
    /// <returns>The value, or null when there is nothing to be had. Any other text is given as it is, even if it is more than one value.</returns>
    public static CopiedWaveValue? GetValue(IDataObject dataObject)
    {
        if (dataObject.GetDataPresent(WaveValueFormat))
            return GetEditorValue(dataObject);

        if (dataObject.GetData(DataFormats.UnicodeText) is string text)
            return new CopiedWaveValue(text, null);

        return null;
    }

    private static CopiedWaveValue? GetEditorValue(IDataObject dataObject)
    {
        dataObject.TryGetData<CopiedWaveValue>(WaveValueFormat, out var copiedWaveValue);

        // Damaged data can leave either of them out, whatever the record says.
        if (copiedWaveValue is { Text: not null, FilePath: not null })
            return copiedWaveValue;

        return null;
    }

    /// <summary>Gets the waves from what is on the clipboard.</summary>
    /// <param name="dataObject">What is on the clipboard.</param>
    /// <returns>
    ///     The waves, or null when there is nothing to be had. If the editor's own format is there but damaged, the text is not used
    ///     in its place, because it does not say which table it is from.
    /// </returns>
    public static CopiedWaveRows? GetRows(IDataObject dataObject)
    {
        if (dataObject.GetDataPresent(WaveRowsFormat))
            return GetEditorRows(dataObject);

        if (dataObject.GetData(DataFormats.UnicodeText) is string text)
            return new CopiedWaveRows(text, null);

        return null;
    }

    private static CopiedWaveRows? GetEditorRows(IDataObject dataObject)
    {
        dataObject.TryGetData<CopiedWaveRows>(WaveRowsFormat, out var copiedWaveRows);

        // Damaged data can leave either of them out, whatever the record says.
        if (copiedWaveRows is { Text: not null, FilePath: not null })
            return copiedWaveRows;

        return null;
    }
}
