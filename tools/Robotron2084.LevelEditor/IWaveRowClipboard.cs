using System.Runtime.InteropServices;

namespace Robotron2084.LevelEditor;

/// <summary>Where a copied wave is kept until it is pasted.</summary>
public interface IWaveRowClipboard
{
    /// <summary>Gets the wave that was copied last.</summary>
    /// <returns>The wave, or null when there is none to be had.</returns>
    CopiedWaveRow? GetRow();

    /// <summary>Keeps a copied wave, in place of anything kept before.</summary>
    /// <param name="copiedWaveRow">The wave.</param>
    /// <exception cref="ExternalException">It could not be kept.</exception>
    void SetRow(CopiedWaveRow copiedWaveRow);
}
