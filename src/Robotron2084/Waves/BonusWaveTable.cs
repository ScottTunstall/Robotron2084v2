using Robotron2084.Persistence;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>
///     The bonus waves: one grunt and a big family, as a reward for rescuing the whole family in several waves in a row
///     (<see cref="WaveTable.WholeFamilyRescuesForBonusWave" />). There is a row for each difficulty setting, and a harder
///     setting has a bigger family. Port only.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>A bonus wave has no other robots, no electrodes, no doors and no robot speech but "BONUS WAVE" as it starts.</item>
///         <item>It is played between two ordinary waves and has no number of its own.</item>
///         <item>Like any wave, it ends when its robots are dead, so the player leaves the grunt alive until everyone is rescued.</item>
///     </list>
/// </remarks>
public static class BonusWaveTable
{
    /// <summary>
    ///     The table, the easiest difficulty setting first. The hardest has a family of 40, which is as many as the family list
    ///     has places for.
    /// </summary>
    public static readonly IReadOnlyList<BonusWaveTableRow> Rows =
    [
        new(1, 7, 6, 7, 20, 9),
        new(1, 7, 7, 8, 19, 8),
        new(1, 8, 8, 8, 18, 7),
        new(1, 9, 8, 9, 17, 6),
        new(1, 9, 9, 10, 16, 5),
        new(1, 10, 10, 10, 15, 4),
        new(1, 11, 10, 11, 14, 4),
        new(1, 11, 11, 12, 13, 4),
        new(1, 12, 12, 12, 12, 3),
        new(1, 13, 12, 13, 11, 3),
        new(1, 13, 13, 14, 10, 3)
    ];

    /// <summary>Gets the parameters of the bonus wave for a difficulty setting.</summary>
    /// <param name="nextWaveNumber">The number of the ordinary wave that comes after it. The bonus wave has that wave's colours.</param>
    /// <param name="difficulty">The difficulty setting, from the lowest to the highest the game allows.</param>
    public static WaveParams GetWaveParams(int nextWaveNumber, int difficulty)
    {
        var row = Rows[Math.Clamp(difficulty, GameSettings.MinimumDifficulty, GameSettings.MaxDifficulty) - GameSettings.MinimumDifficulty];
        return new WaveParams(
            nextWaveNumber,
            row.GruntCount,
            MommyCount: row.MommyCount,
            DaddyCount: row.DaddyCount,
            MikeyCount: row.MikeyCount,
            GruntMoveDelay: row.GruntMoveDelay,
            GruntSpeedFloor: row.GruntSpeedFloor,
            IsBonusWave: true,
            SayBonusWave: true);
    }
}
