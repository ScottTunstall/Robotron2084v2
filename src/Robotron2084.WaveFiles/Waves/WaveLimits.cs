using System.Collections.Frozen;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>How small and how big each number in a wave table may be.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             The arcade's twelve settings have the smallest and biggest values the arcade itself allows them, which it keeps with
///             each setting. Disassembly: the records at <c>$2C20</c>. A grunt's wait may be shorter than its record says,
///             because the arcade's own wave 40 has one that is.
///         </item>
///         <item>The counts are port only. They are more than the arcade ever has, and few enough for the playfield to have room for (notes §179).</item>
///     </list>
/// </remarks>
public static class WaveLimits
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

    /// <summary>The limits of <see cref="WaveTable.WholeFamilyRescuesForBonusWave" />, when a table has it.</summary>
    public static readonly WaveLimit WholeFamilyRescuesForBonusWave = new(1, MostWaves);

    private static readonly WaveLimit GruntLimit = new(0, MostOnPlayfieldAtStart);
    private static readonly WaveLimit FamilyLimit = new(0, MostFamilyMembers);
    private static readonly WaveLimit SpheroidLimit = new(0, 15);
    private static readonly WaveLimit QuarkLimit = new(0, 20);

    /// <summary>The limit of a kind that has no reason for one of its own.</summary>
    private static readonly WaveLimit OrdinaryCountLimit = new(0, 40);

    /// <summary>The limit of each number in a <see cref="WaveTableRow" />, by the parameter's name.</summary>
    private static readonly FrozenDictionary<string, WaveLimit> LimitsByParameterName = new Dictionary<string, WaveLimit>
    {
        [nameof(WaveTableRow.WaveNumber)] = new(1, MostWaves),
        [nameof(WaveTableRow.GruntCount)] = GruntLimit,
        [nameof(WaveTableRow.ElectrodeCount)] = OrdinaryCountLimit,
        [nameof(WaveTableRow.MommyCount)] = FamilyLimit,
        [nameof(WaveTableRow.DaddyCount)] = FamilyLimit,
        [nameof(WaveTableRow.MikeyCount)] = FamilyLimit,
        [nameof(WaveTableRow.HulkCount)] = OrdinaryCountLimit,
        [nameof(WaveTableRow.BrainCount)] = OrdinaryCountLimit,
        [nameof(WaveTableRow.SpheroidCount)] = SpheroidLimit,
        [nameof(WaveTableRow.QuarkCount)] = QuarkLimit,
        [nameof(WaveTableRow.BerzerkRobotCount)] = OrdinaryCountLimit,
        [nameof(WaveTableRow.GruntReserveCount)] = GruntLimit,
        [nameof(WaveTableRow.SpheroidReserveCount)] = SpheroidLimit,
        [nameof(WaveTableRow.QuarkReserveCount)] = QuarkLimit,
        [nameof(WaveTableRow.BerzerkRobotReserveCount)] = OrdinaryCountLimit,
        [nameof(WaveTableRow.Openings)] = new(0, 4),
        [nameof(WaveTableRow.MaxDropsX2)] = new(8, 12),
        [nameof(WaveTableRow.GruntMoveDelay)] = new(3, 20),
        [nameof(WaveTableRow.GruntSpeedFloor)] = new(3, 10),
        [nameof(WaveTableRow.EnforcerFireDelay)] = new(13, 40),
        [nameof(WaveTableRow.SpheroidDropDelay)] = new(12, 40),
        [nameof(WaveTableRow.HulkBeatIntervalArcadeFrames)] = new(5, 9),
        [nameof(WaveTableRow.BrainFireDelay)] = new(25, 80),
        [nameof(WaveTableRow.BrainBeatWaitArcadeFrames)] = new(6, 10),
        [nameof(WaveTableRow.TankFireDelay)] = new(20, 40),
        [nameof(WaveTableRow.ShellSpeed)] = new(160, 255),
        [nameof(WaveTableRow.QuarkDropDelay)] = new(12, 48),
        [nameof(WaveTableRow.QuarkMaxSpeed)] = new(40, 68),
        [nameof(WaveTableRow.TimeLimitInSeconds)] = new(0, 300)
    }.ToFrozenDictionary();

    /// <summary>Gets the limit of a number in a wave.</summary>
    /// <param name="parameterName">The name of the <see cref="WaveTableRow" /> parameter.</param>
    /// <exception cref="ArgumentException">No number has that name.</exception>
    public static WaveLimit Get(string parameterName)
    {
        if (LimitsByParameterName.TryGetValue(parameterName, out var waveLimit))
            return waveLimit;

        throw new ArgumentException($"{parameterName} is not a number in a wave table.", nameof(parameterName));
    }

    /// <summary>Gets the limit of <see cref="WaveTable.RepeatedCount" />, which cannot be more than the waves there are.</summary>
    /// <param name="waveCount">How many waves the table has.</param>
    public static WaveLimit GetForRepeatedCount(int waveCount)
    {
        return new WaveLimit(1, waveCount);
    }
}
