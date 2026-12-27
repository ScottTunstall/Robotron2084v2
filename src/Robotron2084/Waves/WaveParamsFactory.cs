using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>
///     Makes the wave a player is about to play, from the game's settings and from how the player is doing
///     (<see cref="PlayerSlot.Statistics" />).
/// </summary>
/// <param name="gameSettings">The game adjustment settings: the game style, the difficulty, BOZO MODE and the turns each player starts with.</param>
/// <param name="gameMode">How many people are playing, and whether two of them take turns.</param>
/// <param name="timeProvider">Says what month it is, where the player is.</param>
public sealed class WaveParamsFactory(GameSettings gameSettings, GameMode gameMode, TimeProvider timeProvider)
{
    private readonly WaveTableReader _waveTableReader = new();

    /// <summary>
    ///     Gets the wave a player is about to play: what was left after their last death, a bonus wave if they have earned
    ///     one, or a fresh wave.
    /// </summary>
    /// <param name="playerSlot">The player whose turn it is.</param>
    /// <remarks>
    ///     Original source: <c>RRG23.ASM</c> <c>PLRES</c> brings back what <c>PLSAV</c> kept, then eases the first waves for a
    ///     player on
    ///     their last lives (Bozo). The difficulty setting is applied once, when the wave is first made (<c>GETWV</c>), so a
    ///     life after a death does not apply it again.
    /// </remarks>
    public WaveParams GetWaveParams(PlayerSlot playerSlot)
    {
        if (playerSlot.SavedWaveParams is { } saved)
            return ApplyBozoMode(saved, playerSlot);

        if (IsBonusWaveDue(playerSlot))
            return BonusWaveTable.GetWaveParams(playerSlot.Wave, gameSettings.Difficulty);

        // Bozo mercy first, then the difficulty adjustment — the ROM's own order ($2B26 before $2B7C).
        var waveParams = ApplyBozoMode(_waveTableReader.ReadWave(playerSlot.Wave, gameSettings.GameStyle, gameMode), playerSlot);
        var adjusted = DifficultyTuning.Apply(waveParams, gameSettings.Difficulty, playerSlot.Lives);
        return XmasElectrodeSeason.Apply(DoorwayDifficulty.GetWaveParams(adjusted, gameSettings.Difficulty), gameSettings.GameStyle, timeProvider);
    }

    /// <summary>Says whether a player has earned a bonus wave, which comes before their next ordinary one.</summary>
    /// <param name="playerSlot">The player whose turn it is.</param>
    private bool IsBonusWaveDue(PlayerSlot playerSlot)
    {
        var rescuesNeeded = WaveTables.Get(gameSettings.GameStyle, gameMode).WholeFamilyRescuesForBonusWave;
        return playerSlot.Statistics.WholeFamilyRescuesInARow >= rescuesNeeded;
    }

    /// <summary>Eases the wave for a player losing lives early, unless BOZO MODE is switched off on the GAME ADJUSTMENT page.</summary>
    /// <param name="waveParams">The wave's parameters.</param>
    /// <param name="playerSlot">The player whose turn it is.</param>
    private WaveParams ApplyBozoMode(WaveParams waveParams, PlayerSlot playerSlot)
    {
        if (!gameSettings.BozoModeEnabled)
            return waveParams;

        return BozoMode.Apply(waveParams, playerSlot.GetSpareLives(), gameSettings.TurnsPerPlayer);
    }
}
