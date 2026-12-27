using System.Collections.Frozen;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>How small and how big each number in a CLASSIC wave table may be.</summary>
/// <remarks>
///     The other game has limits of its own, so changing these changes nothing there.
///     <list type="bullet">
///         <item>
///             The arcade's twelve settings have the smallest and biggest values the arcade itself allows them, which it keeps with
///             each setting. Disassembly: the records at <c>$2C20</c>. A grunt's wait may be shorter than its record says,
///             because the arcade's own wave 40 has one that is.
///         </item>
///         <item>The counts are port only. They are more than the arcade ever has, and few enough for the playfield to have room for (notes §179).</item>
///     </list>
/// </remarks>
public static class ClassicWaveLimits
{
    /// <summary>The most family members a wave may have, all kinds together. It is how many places the family list has.</summary>
    public const int MostFamilyMembers = 40;

    /// <summary>
    ///     The most robots, electrodes and family members that may be on the playfield as a wave starts, all together. With more,
    ///     there is no room to put each in a place of its own.
    /// </summary>
    public const int MostOnPlayfieldAtStart = 150;

    /// <summary>The most waves a table may have. The arcade counts its waves in a byte, so none has a higher number.</summary>
    public const int MostWaves = 255;

    private static readonly WaveLimit GruntLimit = new(0, MostOnPlayfieldAtStart);
    private static readonly WaveLimit FamilyLimit = new(0, MostFamilyMembers);
    private static readonly WaveLimit SpheroidLimit = new(0, 15);
    private static readonly WaveLimit QuarkLimit = new(0, 20);

    /// <summary>The limit of a kind that has no reason for one of its own.</summary>
    private static readonly WaveLimit OrdinaryCountLimit = new(0, 40);

    /// <summary>The limit of each number in a wave, by its name.</summary>
    private static readonly FrozenDictionary<string, WaveLimit> LimitsByParameterName = new Dictionary<string, WaveLimit>
    {
        [nameof(ClassicWaveTableRow.WaveNumber)] = new(1, MostWaves),
        [nameof(ClassicWaveTableRow.GruntCount)] = GruntLimit,
        [nameof(ClassicWaveTableRow.ElectrodeCount)] = OrdinaryCountLimit,
        [nameof(ClassicWaveTableRow.MommyCount)] = FamilyLimit,
        [nameof(ClassicWaveTableRow.DaddyCount)] = FamilyLimit,
        [nameof(ClassicWaveTableRow.MikeyCount)] = FamilyLimit,
        [nameof(ClassicWaveTableRow.HulkCount)] = OrdinaryCountLimit,
        [nameof(ClassicWaveTableRow.BrainCount)] = OrdinaryCountLimit,
        [nameof(ClassicWaveTableRow.SpheroidCount)] = SpheroidLimit,
        [nameof(ClassicWaveTableRow.QuarkCount)] = QuarkLimit,
        [nameof(ClassicWaveTableRow.MaxEnforcersPerSpheroid)] = new(4, 6),
        [nameof(ClassicWaveTableRow.MaxTanksPerQuark)] = new(4, 6),
        [nameof(ClassicWaveTableRow.GruntMoveDelay)] = new(3, 20),
        [nameof(ClassicWaveTableRow.ShortestGruntMoveDelay)] = new(3, 10),
        [nameof(ClassicWaveTableRow.EnforcerFireDelay)] = new(13, 40),
        [nameof(ClassicWaveTableRow.SpheroidDropDelay)] = new(12, 40),
        [nameof(ClassicWaveTableRow.HulkMoveDelay)] = new(5, 9),
        [nameof(ClassicWaveTableRow.BrainFireDelay)] = new(25, 80),
        [nameof(ClassicWaveTableRow.BrainMoveDelay)] = new(6, 10),
        [nameof(ClassicWaveTableRow.TankFireDelay)] = new(20, 40),
        [nameof(ClassicWaveTableRow.TankShellSpeed)] = new(160, 255),
        [nameof(ClassicWaveTableRow.QuarkDropDelay)] = new(12, 48),
        [nameof(ClassicWaveTableRow.QuarkMaxSpeed)] = new(40, 68)
    }.ToFrozenDictionary();

    /// <summary>Gets the limit of a number in a wave.</summary>
    /// <param name="parameterName">The number's name in <see cref="ClassicWaveTableRow" />.</param>
    /// <exception cref="ArgumentException">No number has that name.</exception>
    public static WaveLimit Get(string parameterName)
    {
        if (LimitsByParameterName.TryGetValue(parameterName, out var waveLimit))
            return waveLimit;

        throw new ArgumentException($"{parameterName} is not a number in a wave table.", nameof(parameterName));
    }
}
