using System.Runtime.InteropServices;

namespace Robotron2084.LevelEditor;

/// <summary>Where copied waves are kept until they are pasted.</summary>
public interface IWaveRowClipboard
{
    /// <summary>Gets what was copied last, by the editor or by a spreadsheet.</summary>
    /// <returns>The waves, or null when there is nothing to be had.</returns>
    CopiedWaveRows? GetRows();

    /// <summary>Keeps copied waves, in place of anything kept before.</summary>
    /// <param name="copiedWaveRows">The waves.</param>
    /// <exception cref="ExternalException">They could not be kept.</exception>
    void SetRows(CopiedWaveRows copiedWaveRows);
}
