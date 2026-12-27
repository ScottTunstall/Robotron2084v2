using Robotron2084.Persistence;
using Robotron2084.Session.Models;

namespace Robotron2084.Waves;

/// <summary>
///     The wave tables. Each game style has one for a one-player or two-player alternate game, and EXTENDED has another for a
///     two-player simultaneous game, so each can be changed without the others.
/// </summary>
/// <remarks>
///     Each is a file in the game's <c>Content/Waves</c> folder (<see cref="WaveTableFile" />), read once. The CLASSIC table and the EXTENDED ones are
///     different types that have nothing in common, so that nothing done for EXTENDED can change CLASSIC.
///     <list type="bullet">
///         <item>
///             <c>ClassicWaveTable.json</c> is the arcade's own table, for the recommended difficulty, checked against
///             <c>ref/robowaves.md</c> (notes §11.1 and §11.2). Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads
///             the table when a wave begins. Disassembly: the counts at <c>$2E24</c> and the settings at <c>$2C20</c>, read by
///             <c>$2B7C</c>.
///         </item>
///         <item>The other two are port only (notes §157, §177).</item>
///     </list>
/// </remarks>
public static class WaveTables
{
    /// <summary>The waves of a one-player or two-player alternate CLASSIC game.</summary>
    private static readonly Lazy<ClassicWaves> Classic = new(WaveTableFolder.Default.LoadClassic);

    /// <summary>The waves of a one-player or two-player alternate EXTENDED game.</summary>
    private static readonly Lazy<ExtendedWaves> Extended = new(() => WaveTableFolder.Default.LoadExtended(WaveTableFileNames.Extended));

    /// <summary>The waves of a two-player simultaneous EXTENDED game.</summary>
    private static readonly Lazy<ExtendedWaves> TwoPlayerSimultaneousExtended =
        new(() => WaveTableFolder.Default.LoadExtended(WaveTableFileNames.TwoPlayerSimultaneousExtended));

    /// <summary>Gets where the waves of a game come from.</summary>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="gameStyle" /> is not a game style, or cannot be played in that mode (<see cref="Session.PlayableGameModes" />).
    /// </exception>
    /// <exception cref="PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public static IWaveSource Get(GameStyle gameStyle, GameMode gameMode)
    {
        return (gameStyle, gameMode) switch
        {
            (GameStyle.Classic, GameMode.OnePlayer or GameMode.TwoPlayerAlternate) => new ClassicWaveSource(GetClassic()),
            (GameStyle.Extended, _) => new ExtendedWaveSource(GetExtended(gameMode)),
            _ => throw new ArgumentOutOfRangeException(nameof(gameStyle), gameStyle, $"There is no wave table for this game style in the mode {gameMode}.")
        };
    }

    /// <summary>Gets the CLASSIC wave table.</summary>
    /// <exception cref="PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public static ClassicWaves GetClassic()
    {
        return Classic.Value;
    }

    /// <summary>Gets an EXTENDED wave table.</summary>
    /// <param name="gameMode">The game mode.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameMode" /> is not a game mode.</exception>
    /// <exception cref="PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public static ExtendedWaves GetExtended(GameMode gameMode)
    {
        return gameMode switch
        {
            GameMode.OnePlayer or GameMode.TwoPlayerAlternate => Extended.Value,
            GameMode.TwoPlayerSimultaneous => TwoPlayerSimultaneousExtended.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(gameMode), gameMode, "There is no wave table for this game mode.")
        };
    }
}
