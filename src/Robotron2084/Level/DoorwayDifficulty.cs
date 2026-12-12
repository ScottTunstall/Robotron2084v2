using Robotron2084.Level.Models;
using Robotron2084.Persistence;
using Robotron2084.Tuning;

namespace Robotron2084.Level;

/// <summary>
///     Makes the robots a wave holds back for its doors, and how many come through a door at a time, match the difficulty
///     setting (port only, notes §157).
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Each reserve count is multiplied by the difficulty setting and divided by the recommended one, so the
///             recommended setting keeps the table's numbers, a harder one holds more back and a setting of 0 holds none.
///         </item>
///         <item>
///             The robots let through a door at a time grow the same way from <see cref="DoorwayTuning.RobotsPerDoor" />,
///             kept from <see cref="DoorwayTuning.FewestRobotsPerDoor" /> to <see cref="DoorwayTuning.MostRobotsPerDoor" />.
///         </item>
///         <item>It is applied once, when the wave is first made, after <see cref="DifficultyTuning" />.</item>
///     </list>
/// </remarks>
public static class DoorwayDifficulty
{
    /// <summary>Gets a wave's parameters with its reserve counts and robots per door set for the difficulty setting.</summary>
    /// <param name="waveParams">The wave as its table gives it.</param>
    /// <param name="difficulty">The difficulty setting, from the lowest to the highest the game allows.</param>
    public static WaveParams GetWaveParams(WaveParams waveParams, int difficulty)
    {
        var setting = Math.Clamp(difficulty, GameSettings.MinimumDifficulty, GameSettings.MaxDifficulty);

        return waveParams with
        {
            GruntReserveCount = GetReserveCount(waveParams.GruntReserveCount, setting),
            BrainReserveCount = GetReserveCount(waveParams.BrainReserveCount, setting),
            SpheroidReserveCount = GetReserveCount(waveParams.SpheroidReserveCount, setting),
            QuarkReserveCount = GetReserveCount(waveParams.QuarkReserveCount, setting),
            TankReserveCount = GetReserveCount(waveParams.TankReserveCount, setting),
            BerzerkRobotReserveCount = GetReserveCount(waveParams.BerzerkRobotReserveCount, setting),
            RobotsPerDoor = GetRobotsPerDoor(setting)
        };
    }

    /// <summary>Gets how many robots come through a door at a time at a difficulty setting.</summary>
    /// <param name="difficulty">The difficulty setting.</param>
    public static int GetRobotsPerDoor(int difficulty)
    {
        var robotsPerDoor = DoorwayTuning.RobotsPerDoor * difficulty / GameSettings.RecommendedDifficulty;
        return Math.Clamp(robotsPerDoor, DoorwayTuning.FewestRobotsPerDoor, DoorwayTuning.MostRobotsPerDoor);
    }

    /// <summary>Gets a reserve count at a difficulty setting: the table's count times the setting over the recommended one.</summary>
    /// <param name="tableCount">The count the table gives.</param>
    /// <param name="difficulty">The difficulty setting.</param>
    private static int GetReserveCount(int tableCount, int difficulty)
    {
        return tableCount * difficulty / GameSettings.RecommendedDifficulty;
    }
}
