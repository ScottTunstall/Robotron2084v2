using Robotron2084.Persistence;
using Robotron2084.Session.Models;

namespace Robotron2084.Waves;

/// <summary>
///     The wave tables. Each game style has two, one for a one-player or two-player alternate game and one for a two-player
///     simultaneous game, so each can be changed without the others.
/// </summary>
/// <remarks>
///     Each is a file in the game's <c>Content/Waves</c> folder (<see cref="WaveTableFile" />), read once.
///     <list type="bullet">
///         <item>
///             <c>ClassicWaveTable.json</c> is the arcade's own table, for the recommended difficulty, checked against
///             <c>ref/robowaves.md</c> (notes §11.1 and §11.2). Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads
///             the table when a wave begins. Disassembly: the counts at <c>$2E24</c> and the settings at <c>$2C20</c>, read by
///             <c>$2B7C</c>. The Christmas trees on wave 1 are not the arcade's: do not revert without asking (notes §168).
///         </item>
///         <item>The other three are port only (notes §157, §177).</item>
///     </list>
/// </remarks>
public static class WaveTables
{
    /// <summary>The waves of a one-player or two-player alternate CLASSIC game.</summary>
    private static readonly Lazy<WaveTable> Classic = CreateLazyTable(WaveTableFileNames.Classic);

    /// <summary>The waves of a one-player or two-player alternate EXTENDED game.</summary>
    private static readonly Lazy<WaveTable> Extended = CreateLazyTable(WaveTableFileNames.Extended);

    /// <summary>The waves of a two-player simultaneous CLASSIC game.</summary>
    private static readonly Lazy<WaveTable> TwoPlayerSimultaneousClassic = CreateLazyTable(WaveTableFileNames.TwoPlayerSimultaneousClassic);

    /// <summary>The waves of a two-player simultaneous EXTENDED game.</summary>
    private static readonly Lazy<WaveTable> TwoPlayerSimultaneousExtended = CreateLazyTable(WaveTableFileNames.TwoPlayerSimultaneousExtended);

    /// <summary>Gets the wave table for a game style and game mode.</summary>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    /// <exception cref="PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public static WaveTable Get(GameStyle gameStyle, GameMode gameMode)
    {
        var isSimultaneous = gameMode == GameMode.TwoPlayerSimultaneous;
        return gameStyle switch
        {
            GameStyle.Classic when isSimultaneous => TwoPlayerSimultaneousClassic.Value,
            GameStyle.Classic => Classic.Value,
            GameStyle.Extended when isSimultaneous => TwoPlayerSimultaneousExtended.Value,
            GameStyle.Extended => Extended.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(gameStyle), gameStyle, "Not a game style.")
        };
    }

    /// <summary>Makes a table that is loaded from its file the first time it is asked for.</summary>
    /// <param name="fileName">The file's name, one of <see cref="WaveTableFileNames" />.</param>
    private static Lazy<WaveTable> CreateLazyTable(string fileName)
    {
        return new Lazy<WaveTable>(() => WaveTableFolder.Default.Load(fileName));
    }
}
