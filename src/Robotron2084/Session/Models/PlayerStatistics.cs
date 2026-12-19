using Robotron2084.Waves;

namespace Robotron2084.Session.Models;

/// <summary>
///     How a player is doing in this game. <see cref="WaveParamsSelector" /> reads it to choose what their next wave has in
///     it. Port only.
/// </summary>
/// <remarks>
///     A new game starts with every count at 0. <see cref="PlayerSlot.RecordWaveCleared" /> brings the counts up to date each
///     time the player clears a wave. Anything may change them, and a new statistic is a new property here.
/// </remarks>
public sealed class PlayerStatistics
{
    /// <summary>How many times the player has been a chicken (<see cref="PlayerSlot.IsChicken" />): once for each wave that made them one.</summary>
    public int TimesChicken { get; set; }

    /// <summary>How many waves the player has rescued the whole family in, counting every life they took to clear the wave.</summary>
    public int WholeFamilyRescues { get; set; }

    /// <summary>
    ///     How many waves in a row, up to the last one cleared, the player has rescued the whole family in. It goes back to 0
    ///     when they miss anyone, and when they clear a bonus wave (<see cref="BonusWaveTable" />).
    /// </summary>
    public int WholeFamilyRescuesInARow { get; set; }
}
