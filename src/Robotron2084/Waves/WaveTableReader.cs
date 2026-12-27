using Robotron2084.Session.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>Reads what each wave contains from its wave table: how many of each robot, and how fast and how often they act.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads the wave
///             tables when a wave begins
///         </item>
///         <item>
///             Disassembly: <c>$2B7C</c>, which reads the counts at <c>$2E24</c> and the settings at
///             <c>$2C20</c>
///         </item>
///     </list>
///     <para>
///         Each game style and game mode has its own wave table (<see cref="WaveTables" />, notes §11, §157), where the
///         waves after the last repeat the ones at the end of the table.
///     </para>
/// </remarks>
public sealed class WaveTableReader
{
    /// <summary>Reads what a wave contains from the wave table for its game style and game mode (<see cref="WaveTables" />).</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <param name="gameStyle">The game style.</param>
    /// <param name="gameMode">The game mode.</param>
    /// <returns>The wave's parameters.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameStyle" /> is not a game style.</exception>
    /// <exception cref="Persistence.PersistenceException">The table's file cannot be read, or has waves in it that cannot be played.</exception>
    public WaveParams ReadWave(int waveNumber, GameStyle gameStyle, GameMode gameMode)
    {
        var waveTableRow = WaveTables.Get(gameStyle, gameMode).GetParameters(waveNumber);
        return WaveParams.CreateFromWave(waveNumber, waveTableRow);
    }
}
