using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Waves;

/// <summary>
///     A table of waves: for each of them, how many of each robot there are, and how fast and how often they
///     act. Each game style and game mode has its own (<see cref="WaveTables" />), so each can be changed without the
///     others.
/// </summary>
/// <remarks>
///     The arcade's table has forty waves, and the last twenty of them repeat for ever (<see cref="ResolveWave" />). A table
///     with more waves says how many it has (<see cref="WaveCount" />) and how many repeat (<see cref="RepeatedCount" />).
///     Every column holds one value for each wave.
/// </remarks>
public sealed class WaveTable
{
    /// <summary>How many waves at the end of the table repeat for ever after its last one. The arcade's number is 20.</summary>
    public int RepeatedCount { get; init; } = 20;

    /// <summary>How many waves the table has. The arcade's number is 40.</summary>
    public int WaveCount { get; init; } = 40;

    /// <summary>How many of the author's own Berzerk robots each wave has (port only).</summary>
    public required IReadOnlyList<int> BerzerkRobots { get; init; }

    /// <summary>
    ///     How many seconds each wave lasts at the most, or 0 for as long as it takes. Null when no wave has a time limit (port
    ///     only, notes §177). The last ten seconds are shown behind everything on the playfield, and spoken.
    /// </summary>
    public IReadOnlyList<int>? TimeLimitInSeconds { get; init; }

    /// <summary>
    ///     Whether each wave is a special one, there to reward the players or to frighten them (port only, notes §177). Nobody
    ///     is a chicken for the family left behind on a special wave, and it does not count as one of the waves in a row that
    ///     earn a bonus wave. Null when the table has none.
    /// </summary>
    public IReadOnlyList<bool>? IsSpecialWave { get; init; }

    /// <summary>
    ///     Whether the Berzerk robot says "BONUS WAVE" as each wave starts, with the words on the playfield (port only, notes §177). It is said whether or not the
    ///     wave has <see cref="BerzerkSpeak" /> on. Null when the table has no such wave.
    /// </summary>
    public IReadOnlyList<bool>? SayBonusWave { get; init; }

    /// <summary>
    ///     How many of the Berzerk robots each wave holds back, to come in later through the doors in the playfield's walls (port only,
    ///     notes §157). The CLASSIC one-player table has none.
    /// </summary>
    public required IReadOnlyList<int> BerzerkRobotsReserve { get; init; }

    /// <summary>
    ///     Whether the EvilOttos come in to hurry the players up, for each wave (port only, notes §167). Only the EXTENDED tables
    ///     have it on.
    /// </summary>
    public required IReadOnlyList<bool> EvilOttos { get; init; }

    /// <summary>
    ///     Whether the electrodes are Christmas trees in December, for each wave (port only, notes §168). The CLASSIC tables have
    ///     it on for wave 1 only, and the EXTENDED ones for waves 1 to 7.
    /// </summary>
    public required IReadOnlyList<bool> XmasTreeElectrodes { get; init; }

    /// <summary>
    ///     Whether some of the Christmas trees are presents instead, at random, for each wave (port only, notes §168). A wave
    ///     needs <see cref="XmasTreeElectrodes" /> on as well. Null when the table has none, as in CLASSIC.
    /// </summary>
    public IReadOnlyList<bool>? XmasPresentElectrodes { get; init; }

    /// <summary>
    ///     Whether the Berzerk robots' speech is on, for each wave (port only, notes §149). The EXTENDED tables have it on
    ///     for the grunt waves with no brains or quarks.
    /// </summary>
    public required IReadOnlyList<bool> BerzerkSpeak { get; init; }

    /// <summary>
    ///     How many fiftieths of a second there are from one of a brain's beats to the next, for each wave. A smaller
    ///     number is a faster brain.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BRNSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE63</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> BrainBeatWaitArcadeFrames { get; init; }

    /// <summary>The longest a brain waits between cruise missiles, for each wave.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRB10.ASM</c> <c>BSHTIM</c>.</item>
    ///         <item>Disassembly: <c>$BE62</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> BrainFireDelay { get; init; }

    /// <summary>How many brains each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Brains { get; init; }

    /// <summary>How many Daddies each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Daddies { get; init; }

    /// <summary>How many electrodes each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Electrodes { get; init; }

    /// <summary>
    ///     Which type of electrode each wave has (port only, notes §177). Null when every wave has the arcade's
    ///     (<see cref="ElectrodeType.Ordinary" />).
    /// </summary>
    public IReadOnlyList<ElectrodeType>? ElectrodeTypes { get; init; }

    /// <summary>How long an enforcer waits between sparks, for each wave. A smaller number is faster fire.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>ENSTIM</c>.</item>
    ///         <item>Disassembly: <c>$BE5F</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> EnforcerFireDelay { get; init; }

    /// <summary>Whether Gorf's speech is on, for each wave (port only, notes §153).</summary>
    public required IReadOnlyList<bool> GorfSpeak { get; init; }

    /// <summary>The longest a grunt waits between moves, in beats, for each wave. A smaller number is a faster grunt.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Each grunt waits a random time up to this, so the grunts do not all move at once (notes §29).
    ///             Original source: <c>RRP8.ASM</c> <c>ROBSPD</c>.
    ///         </item>
    ///         <item>Disassembly: <c>$BE5C</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> GruntMoveDelay { get; init; }

    /// <summary>The fewest beats that the grunts' speed-ups may bring a grunt's longest wait down to, for each wave.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRP8.ASM</c> <c>RMXSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE5D</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> GruntSpeedFloor { get; init; }

    /// <summary>How many grunts each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Grunts { get; init; }

    /// <summary>
    ///     How many grunts each wave holds back, to come in later through the doors in the playfield's walls (port only,
    ///     notes §157). The CLASSIC one-player table has none.
    /// </summary>
    public required IReadOnlyList<int> GruntsReserve { get; init; }

    /// <summary>How many fiftieths of a second pass between a hulk's beats, for each wave. A smaller number is a faster hulk.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRH11.ASM</c> <c>HLKSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE61</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> HulkBeatIntervalArcadeFrames { get; init; }

    /// <summary>How many hulks each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Hulks { get; init; }

    /// <summary>
    ///     Twice the most that a spheroid or quark may drop, for each wave. Each picks a random number up to this when it is
    ///     made, and drops half of it, rounded up.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>ENFNUM</c>.</item>
    ///         <item>Disassembly: <c>$BE5E</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> MaxDropsX2 { get; init; }

    /// <summary>How many Mikeys each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Mikeys { get; init; }

    /// <summary>How many Mommies each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Mommies { get; init; }

    /// <summary>
    ///     How many doors open in the playfield's walls each time robots the wave holds back are let in, for each wave (port
    ///     only, notes §157). A wave that holds robots back needs at least one.
    /// </summary>
    public required IReadOnlyList<int> Openings { get; init; }

    /// <summary>
    ///     How long a quark waits before dropping a tank, for each wave. It waits a random time up to this at first, and
    ///     up to half of it plus one after each drop.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>TDPTIM</c>.</item>
    ///         <item>Disassembly: <c>$BE66</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> QuarkDropDelay { get; init; }

    /// <summary>How fast a quark may drift, for each wave. A bigger number is a faster quark.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SQSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE67</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> QuarkMaxSpeed { get; init; }

    /// <summary>How many quarks each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Quarks { get; init; }

    /// <summary>
    ///     How many quarks each wave holds back, to come in later through the doors in the playfield's walls (port only,
    ///     notes §157). The CLASSIC one-player table has none.
    /// </summary>
    public required IReadOnlyList<int> QuarksReserve { get; init; }

    /// <summary>
    ///     How fast a tank shell flies, and how well it is aimed, for each wave. A bigger number is a faster shell (notes
    ///     §11.5).
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SHLSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE65</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> ShellSpeed { get; init; }

    /// <summary>
    ///     How long a spheroid waits before dropping an enforcer, for each wave. It waits a random time up to this each
    ///     time.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>CDPTIM</c>.</item>
    ///         <item>Disassembly: <c>$BE60</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> SpheroidDropDelay { get; init; }

    /// <summary>How many spheroids each wave has.</summary>
    /// <remarks>Disassembly: the counts at <c>$2E24</c>.</remarks>
    public required IReadOnlyList<int> Spheroids { get; init; }

    /// <summary>
    ///     How many waves in a row a player must rescue the whole family in to earn a bonus wave (<see cref="BonusWaveTable" />), or null when
    ///     the game has no bonus waves (port only).
    /// </summary>
    public int? WholeFamilyRescuesForBonusWave { get; init; }

    /// <summary>
    ///     How many spheroids each wave holds back, to come in later through the doors in the playfield's walls (port only,
    ///     notes §157). The CLASSIC one-player table has none.
    /// </summary>
    public required IReadOnlyList<int> SpheroidsReserve { get; init; }

    /// <summary>How many beats a tank waits between shells, for each wave. A smaller number is faster fire.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             A random number of beats is added to it before a tank's first shell. Original source:
    ///             <c>RRTK4.ASM</c> <c>TNKSHT</c>.
    ///         </item>
    ///         <item>Disassembly: <c>$BE64</c>.</item>
    ///     </list>
    /// </remarks>
    public required IReadOnlyList<int> TankFireDelay { get; init; }

    /// <summary>
    ///     Gets the table's row for a wave. A wave after the table's last gets the row of the matching wave among those that
    ///     repeat.
    /// </summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <exception cref="InvalidOperationException">
    ///     A column does not hold exactly one value for each wave, or <see cref="RepeatedCount" /> is not from 1 to <see cref="WaveCount" />.
    /// </exception>
    public WaveTableRow GetParameters(int waveNumber)
    {
        if (!IsComplete())
            throw new InvalidOperationException($"Every column of a wave table must hold exactly {WaveCount} values.");

        var wave = ResolveWave(waveNumber);
        var i = wave - 1;
        return new WaveTableRow(
            wave,
            Grunts[i],
            Electrodes[i],
            Mommies[i],
            Daddies[i],
            Mikeys[i],
            Hulks[i],
            Brains[i],
            Spheroids[i],
            Quarks[i],
            BerzerkRobots[i],
            GruntsReserve[i],
            SpheroidsReserve[i],
            QuarksReserve[i],
            BerzerkRobotsReserve[i],
            Openings[i],
            BerzerkSpeak[i],
            GorfSpeak[i],
            EvilOttos[i],
            XmasTreeElectrodes[i],
            MaxDropsX2[i],
            GruntMoveDelay[i],
            GruntSpeedFloor[i],
            EnforcerFireDelay[i],
            SpheroidDropDelay[i],
            HulkBeatIntervalArcadeFrames[i],
            BrainFireDelay[i],
            BrainBeatWaitArcadeFrames[i],
            TankFireDelay[i],
            ShellSpeed[i],
            QuarkDropDelay[i],
            QuarkMaxSpeed[i],
            ElectrodeTypes?[i] ?? ElectrodeType.Ordinary,
            IsOn(IsSpecialWave, i),
            IsOn(SayBonusWave, i),
            TimeLimitInSeconds?[i] ?? 0,
            IsOn(XmasPresentElectrodes, i));
    }

    /// <summary>Says whether every column the table has holds exactly one value for each wave.</summary>
    public bool IsComplete()
    {
        IReadOnlyList<bool>?[] switches = [BerzerkSpeak, GorfSpeak, EvilOttos, XmasTreeElectrodes, IsSpecialWave, SayBonusWave, XmasPresentElectrodes];
        return switches.All(IsAbsentOrComplete) && IsAbsentOrComplete(ElectrodeTypes) && IsAbsentOrComplete(TimeLimitInSeconds) &&
               GetColumns().All(IsAbsentOrComplete);
    }

    /// <summary>Works out which row of the table a wave uses: its own up to the last, then the ones that repeat, over and over.</summary>
    /// <param name="waveNumber">The wave number, starting at 1.</param>
    /// <returns>The wave number, from 1 to <see cref="WaveCount" />.</returns>
    /// <exception cref="InvalidOperationException"><see cref="RepeatedCount" /> is not from 1 to <see cref="WaveCount" />.</exception>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which subtracts 20 while the wave is over 40.</item>
    ///         <item>Disassembly: <c>$2B7C</c>.</item>
    ///     </list>
    /// </remarks>
    public int ResolveWave(int waveNumber)
    {
        if (RepeatedCount < 1 || RepeatedCount > WaveCount)
            throw new InvalidOperationException($"A wave table of {WaveCount} waves cannot repeat its last {RepeatedCount}.");

        var wave = Math.Max(1, waveNumber);
        while (wave > WaveCount)
            wave -= RepeatedCount;

        return wave;
    }

    /// <summary>Says whether a column holds one value for each wave, or is one the table leaves out.</summary>
    /// <param name="column">The column, or null when the table leaves it out.</param>
    private bool IsAbsentOrComplete<T>(IReadOnlyList<T>? column)
    {
        return column is null || column.Count == WaveCount;
    }

    /// <summary>Says whether a switch is on for a wave. One the table leaves out is off for all of them.</summary>
    /// <param name="column">The switch's column, or null when the table leaves it out.</param>
    /// <param name="index">The wave's place in the column, counting from 0.</param>
    private static bool IsOn(IReadOnlyList<bool>? column, int index)
    {
        return column is not null && column[index];
    }

    /// <summary>Gets every column of numbers that all tables have, so they can be checked together.</summary>
    private IReadOnlyList<int>[] GetColumns()
    {
        return
        [
            Grunts,
            Electrodes,
            Mommies,
            Daddies,
            Mikeys,
            Hulks,
            Brains,
            Spheroids,
            Quarks,
            BerzerkRobots,
            GruntsReserve,
            SpheroidsReserve,
            QuarksReserve,
            BerzerkRobotsReserve,
            Openings,
            MaxDropsX2,
            GruntMoveDelay,
            GruntSpeedFloor,
            EnforcerFireDelay,
            SpheroidDropDelay,
            HulkBeatIntervalArcadeFrames,
            BrainFireDelay,
            BrainBeatWaitArcadeFrames,
            TankFireDelay,
            ShellSpeed,
            QuarkDropDelay,
            QuarkMaxSpeed
        ];
    }
}
