using System.Runtime.InteropServices;

namespace Robotron2084.LevelEditor;

/// <summary>Where copied waves, or one copied value, are kept until they are pasted.</summary>
public interface IWaveRowClipboard
{
    /// <summary>Gets what was copied last, by the editor or by a spreadsheet.</summary>
    /// <returns>The waves, or null when there is nothing to be had.</returns>
    CopiedWaveRows? GetRows();

    /// <summary>Keeps copied waves, in place of anything kept before.</summary>
    /// <param name="copiedWaveRows">The waves.</param>
    /// <exception cref="ExternalException">They could not be kept.</exception>
    void SetRows(CopiedWaveRows copiedWaveRows);

    /// <summary>Gets what was copied last, by the editor or by another program, as one value. It may be more than that: whoever pastes it has to look.</summary>
    /// <returns>The value, or null when there is nothing to be had.</returns>
    CopiedWaveValue? GetValue();

    /// <summary>Keeps a copied value, in place of anything kept before.</summary>
    /// <param name="copiedWaveValue">The value.</param>
    /// <exception cref="ExternalException">It could not be kept.</exception>
    void SetValue(CopiedWaveValue copiedWaveValue);
}
