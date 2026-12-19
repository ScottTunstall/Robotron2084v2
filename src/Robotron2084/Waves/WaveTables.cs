using Robotron2084.Level.Models;
using Robotron2084.Session.Models;

namespace Robotron2084.Waves;

/// <summary>
///     Picks the wave table for a game style and game mode. Each has its own, so each can be changed without the others:
///     a one-player or two-player alternate game reads <see cref="ClassicWaveTable" /> or <see cref="ExtendedWaveTable" />,
///     and a two-player simultaneous game reads <see cref="TwoPlayerSimultaneousClassicWaveTable" /> or
///     <see cref="TwoPlayerSimultaneousExtendedWaveTable" />.
/// </summary>
public static class WaveTables
{
    /// <summary>Gets the wave table for a game style and game mode.</summary>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    public static WaveTable Get(GameStyle gameStyle, GameMode gameMode)
    {
        var isSimultaneous = gameMode == GameMode.TwoPlayerSimultaneous;
        return gameStyle switch
        {
            GameStyle.Classic when isSimultaneous => TwoPlayerSimultaneousClassicWaveTable.Table,
            GameStyle.Classic => ClassicWaveTable.Table,
            GameStyle.Extended when isSimultaneous => TwoPlayerSimultaneousExtendedWaveTable.Table,
            GameStyle.Extended => ExtendedWaveTable.Table,
            _ => throw new ArgumentOutOfRangeException(nameof(gameStyle), gameStyle, "Not a game style.")
        };
    }
}
