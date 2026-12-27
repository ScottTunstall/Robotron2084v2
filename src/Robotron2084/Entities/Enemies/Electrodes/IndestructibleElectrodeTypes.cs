using Robotron2084.Entities.Enemies.Electrodes.Models;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>The types of electrode that nothing can destroy, one row for each. Port only.</summary>
/// <remarks>
///     To add a type:
///     <list type="number">
///         <item>Put its sprite in <c>Content/Sprites/</c> and run <c>tools/generate-mgcb.py</c>.</item>
///         <item>Add it to <see cref="ExtendedElectrodeType" />.</item>
///         <item>Give it a row here, with its name for the sprite test page and the size of the sprite.</item>
///         <item>Use it in the <c>ElectrodeType</c> column of a wave table.</item>
///     </list>
/// </remarks>
public static class IndestructibleElectrodeTypes
{
    /// <summary>Every type of indestructible electrode.</summary>
    public static readonly IReadOnlyList<IndestructibleElectrodeTypeRow> All =
    [
        new(ExtendedElectrodeType.Block, "BLOCK", "Sprites/Electrode_Block", (16, 16))
    ];

    /// <summary>Finds the row of a type.</summary>
    /// <param name="electrodeType">The type, or null when the wave has none.</param>
    /// <returns>The row, or null when electrodes of this type can be destroyed.</returns>
    public static IndestructibleElectrodeTypeRow? Find(ExtendedElectrodeType? electrodeType)
    {
        return All.FirstOrDefault(row => row.ElectrodeType == electrodeType);
    }
}
