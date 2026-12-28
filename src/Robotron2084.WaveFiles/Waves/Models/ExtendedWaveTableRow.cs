using Robotron2084.Entities.Enemies.Electrodes.Models;

namespace Robotron2084.Waves.Models;

/// <summary>One wave of an EXTENDED game: how many of each robot it has, how fast and how often they act, and everything the port adds.</summary>
/// <remarks>
///     It has nothing in common with <see cref="ClassicWaveTableRow" />, so that nothing done here can change a CLASSIC wave.
///     The values are the ones for the recommended difficulty. <c>DifficultyTuning</c>
///     moves them for other settings.
///     <list type="bullet">
///         <item>Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads a wave's counts and settings when it begins.</item>
///         <item>Disassembly: the counts at <c>$2E24</c> and the settings at <c>$2C20</c>. Each setting below names where the arcade keeps it.</item>
///     </list>
///     The parameters with a default value are the ones a wave table's file may leave out.
/// </remarks>
/// <param name="WaveNumber">The wave this row is for, from 1 to the table's last. Later waves repeat the ones at the end of the table.</param>
/// <param name="GruntCount">How many grunts the wave starts with.</param>
/// <param name="ElectrodeCount">How many electrodes the wave starts with.</param>
/// <param name="MommyCount">How many Mommies the wave starts with.</param>
/// <param name="DaddyCount">How many Daddies the wave starts with.</param>
/// <param name="MikeyCount">How many Mikeys the wave starts with.</param>
/// <param name="HulkCount">How many hulks the wave starts with.</param>
/// <param name="BrainCount">
///     How many brains the wave starts with. None can be held back for the doors: a brain that came in through one could
///     reach a family member before a player had a chance to save them.
/// </param>
/// <param name="SpheroidCount">How many spheroids the wave starts with.</param>
/// <param name="QuarkCount">How many quarks the wave starts with.</param>
/// <param name="BerzerkRobotCount">How many of the author's own Berzerk robots the wave starts with (port only).</param>
/// <param name="GruntReserveCount">How many grunts the wave holds back to come in through the doors (port only, notes §157).</param>
/// <param name="SpheroidReserveCount">How many spheroids the wave holds back to come in through the doors (port only).</param>
/// <param name="QuarkReserveCount">How many quarks the wave holds back to come in through the doors (port only).</param>
/// <param name="BerzerkRobotReserveCount">How many Berzerk robots the wave holds back to come in through the doors (port only).</param>
/// <param name="Openings">How many doors open each time the robots the wave holds back come in (port only, notes §157). A wave that holds robots back needs at least one.</param>
/// <param name="BerzerkSpeak">Whether the Berzerk robots' speech is on (port only).</param>
/// <param name="MaxEnforcersPerSpheroid">
///     The most enforcers a spheroid may drop. The game multiplies it by 2, picks a random number up to that, and drops half of it, rounded up.
///     The arcade has the doubled number, and shares it with the quarks (notes §182).
///     Original source: <c>ENFNUM</c>. Disassembly: <c>$BE5E</c>.
/// </param>
/// <param name="MaxTanksPerQuark">The most tanks a quark may drop. It is picked in the same way as a spheroid's enforcers.</param>
/// <param name="GruntMoveDelay">
///     The longest a grunt waits between moves, in beats. A smaller number is a faster grunt. Each grunt waits a random time up to this, so the grunts do not all move at once (notes §29).
///     Original source: <c>RRP8.ASM</c> <c>ROBSPD</c>. Disassembly: <c>$BE5C</c>.
/// </param>
/// <param name="ShortestGruntMoveDelay">
///     The fewest beats that the grunts' speed-ups may bring a grunt's longest wait down to.
///     Original source: <c>RRP8.ASM</c> <c>RMXSPD</c>. Disassembly: <c>$BE5D</c>.
/// </param>
/// <param name="EnforcerFireDelay">
///     How long an enforcer waits between sparks. A smaller number is faster fire.
///     Original source: <c>RRC11.ASM</c> <c>ENSTIM</c>. Disassembly: <c>$BE5F</c>.
/// </param>
/// <param name="SpheroidDropDelay">
///     How long a spheroid waits before dropping an enforcer. A smaller number is a quicker drop. It waits a random time up to this each time.
///     Original source: <c>RRC11.ASM</c> <c>CDPTIM</c>. Disassembly: <c>$BE60</c>.
/// </param>
/// <param name="HulkMoveDelay">
///     How many fiftieths of a second there are from one of a hulk's beats to the next. A smaller number is a faster hulk.
///     Original source: <c>RRH11.ASM</c> <c>HLKSPD</c>. Disassembly: <c>$BE61</c>.
/// </param>
/// <param name="BrainFireDelay">
///     The longest a brain waits between cruise missiles, in beats.
///     Original source: <c>RRB10.ASM</c> <c>BSHTIM</c>. Disassembly: <c>$BE62</c>.
/// </param>
/// <param name="BrainMoveDelay">
///     How many fiftieths of a second there are from one of a brain's beats to the next. A smaller number is a faster brain.
///     Original source: <c>RRB10.ASM</c> <c>BRNSPD</c>. Disassembly: <c>$BE63</c>.
/// </param>
/// <param name="TankFireDelay">
///     How many beats a tank waits between shells. A smaller number is faster fire. A random number of beats is added to it before a tank's first shell.
///     Original source: <c>RRTK4.ASM</c> <c>TNKSHT</c>. Disassembly: <c>$BE64</c>.
/// </param>
/// <param name="TankShellSpeed">
///     How fast tank shells fly. A bigger number is a faster shell. It also says how well they are aimed (notes §11.5).
///     Original source: <c>RRTK4.ASM</c> <c>SHLSPD</c>. Disassembly: <c>$BE65</c>.
/// </param>
/// <param name="QuarkDropDelay">
///     How long a quark waits before dropping a tank. A smaller number is a quicker drop. It waits a random time up to this at first, and up to half of it plus one after each drop.
///     Original source: <c>RRTK4.ASM</c> <c>TDPTIM</c>. Disassembly: <c>$BE66</c>.
/// </param>
/// <param name="QuarkMaxSpeed">
///     How fast a quark may drift. A bigger number is a faster quark.
///     Original source: <c>RRTK4.ASM</c> <c>SQSPD</c>. Disassembly: <c>$BE67</c>.
/// </param>
/// <param name="ElectrodeType">Which type of electrode the wave has: one of the arcade's shapes, or one of the port's own (notes §177).</param>
/// <param name="IsSpecialWave">Whether the wave is a special one, to reward or to frighten the players (port only, notes §177). Nobody is a chicken for the family left behind on one, and it does not count as one of the waves in a row that earn a bonus wave.</param>
/// <param name="IsBonusWave">Whether the wave is a bonus wave (port only, notes §177). The Berzerk robot says "BONUS WAVE" as it starts, with the words on the playfield, and it can have a time limit. It is said whether or not <paramref name="BerzerkSpeak" /> is on.</param>
/// <param name="TimeLimitInSeconds">How many seconds the wave lasts at the most, or 0 for as long as it takes (port only, notes §177). The level editor only lets a bonus wave have one. The last ten seconds are shown behind everything on the playfield, and spoken.</param>
public sealed record ExtendedWaveTableRow(
    int WaveNumber,
    int GruntCount,
    int ElectrodeCount,
    int MommyCount,
    int DaddyCount,
    int MikeyCount,
    int HulkCount,
    int BrainCount,
    int SpheroidCount,
    int QuarkCount,
    int BerzerkRobotCount,
    int GruntReserveCount,
    int SpheroidReserveCount,
    int QuarkReserveCount,
    int BerzerkRobotReserveCount,
    int Openings,
    bool BerzerkSpeak,
    int MaxEnforcersPerSpheroid,
    int MaxTanksPerQuark,
    int GruntMoveDelay,
    int ShortestGruntMoveDelay,
    int EnforcerFireDelay,
    int SpheroidDropDelay,
    int HulkMoveDelay,
    int BrainFireDelay,
    int BrainMoveDelay,
    int TankFireDelay,
    int TankShellSpeed,
    int QuarkDropDelay,
    int QuarkMaxSpeed,
    ExtendedElectrodeType ElectrodeType,
    bool IsSpecialWave = false,
    bool IsBonusWave = false,
    int TimeLimitInSeconds = 0)
{
    /// <summary>
    ///     Gets what is wrong with the wave: numbers that are too small or too big (<see cref="ExtendedWaveLimits" />), too much on the
    ///     playfield at once, robots nothing can let in, or nothing for the players to do.
    /// </summary>
    /// <returns>The problems, or nothing when the wave can be played.</returns>
    public IReadOnlyList<WaveProblem> GetProblems()
    {
        var limitProblems = WaveChecks.GetLimitProblems(GetNumbers(), ExtendedWaveLimits.Get);
        if (limitProblems.Count > 0)
            return limitProblems;

        List<WaveProblem> problems = [];
        problems.AddRange(WaveChecks.GetFamilyProblems(GetFamilyCount(), ExtendedWaveLimits.MostFamilyMembers, [nameof(MommyCount), nameof(DaddyCount), nameof(MikeyCount)]));
        problems.AddRange(WaveChecks.GetCrowdingProblems(GetCountOfEnemiesWhoMustDie() + HulkCount + ElectrodeCount + GetFamilyCount(), ExtendedWaveLimits.MostOnPlayfieldAtStart,
        [
            nameof(GruntCount), nameof(ElectrodeCount), nameof(MommyCount), nameof(DaddyCount), nameof(MikeyCount), nameof(HulkCount),
            nameof(BrainCount), nameof(SpheroidCount), nameof(QuarkCount), nameof(BerzerkRobotCount)
        ]));
        AddDoorProblems(problems);
        AddNothingToDoProblems(problems);
        return problems;
    }

    /// <summary>Says whether the wave holds robots back, to come in through the doors.</summary>
    public bool HasRobotsHeldBack()
    {
        return GetReserveCount() > 0;
    }

    /// <summary>Adds a problem when the wave holds robots back and has no door to let them in by, so that it could never be won.</summary>
    /// <param name="problems">The problems found so far.</param>
    private void AddDoorProblems(List<WaveProblem> problems)
    {
        var robotsHeldBack = GetReserveCount();
        if (robotsHeldBack > 0 && Openings == 0)
            problems.Add(new WaveProblem($"{robotsHeldBack} robots are held back, but no doors open, so they can never come in.", [nameof(Openings)]));
    }

    /// <summary>Adds a problem when the wave would be over as soon as it starts.</summary>
    /// <param name="problems">The problems found so far.</param>
    private void AddNothingToDoProblems(List<WaveProblem> problems)
    {
        var hasRobotsToKill = GetCountOfEnemiesWhoMustDie() + GetReserveCount() > 0;
        var isTimedRescue = TimeLimitInSeconds > 0 && GetFamilyCount() > 0;
        if (!hasRobotsToKill && !isTimedRescue)
            problems.Add(new WaveProblem(
                "The wave would end at once. It needs a robot that can be killed (not only hulks), or a family to rescue in a bonus wave with a time limit.",
                [
                    nameof(GruntCount), nameof(BrainCount), nameof(SpheroidCount), nameof(QuarkCount), nameof(BerzerkRobotCount), nameof(TimeLimitInSeconds)
                ]));
    }

    /// <summary>Gets how many family members there are, all kinds together.</summary>
    private int GetFamilyCount()
    {
        return MommyCount + DaddyCount + MikeyCount;
    }

    /// <summary>Gets how many robots on the playfield at the start must be killed to win the wave. Hulks cannot be killed.</summary>
    private int GetCountOfEnemiesWhoMustDie()
    {
        return GruntCount + BrainCount + SpheroidCount + QuarkCount + BerzerkRobotCount;
    }

    /// <summary>Gets how many robots are held back for the doors.</summary>
    private int GetReserveCount()
    {
        return GruntReserveCount + SpheroidReserveCount + QuarkReserveCount + BerzerkRobotReserveCount;
    }

    /// <summary>Gets every number that has a limit, with its name. The wave's own number is checked by its place in the table.</summary>
    private (string Name, int Value)[] GetNumbers()
    {
        return
        [
            (nameof(GruntCount), GruntCount),
            (nameof(ElectrodeCount), ElectrodeCount),
            (nameof(MommyCount), MommyCount),
            (nameof(DaddyCount), DaddyCount),
            (nameof(MikeyCount), MikeyCount),
            (nameof(HulkCount), HulkCount),
            (nameof(BrainCount), BrainCount),
            (nameof(SpheroidCount), SpheroidCount),
            (nameof(QuarkCount), QuarkCount),
            (nameof(BerzerkRobotCount), BerzerkRobotCount),
            (nameof(GruntReserveCount), GruntReserveCount),
            (nameof(SpheroidReserveCount), SpheroidReserveCount),
            (nameof(QuarkReserveCount), QuarkReserveCount),
            (nameof(BerzerkRobotReserveCount), BerzerkRobotReserveCount),
            (nameof(Openings), Openings),
            (nameof(MaxEnforcersPerSpheroid), MaxEnforcersPerSpheroid),
            (nameof(MaxTanksPerQuark), MaxTanksPerQuark),
            (nameof(GruntMoveDelay), GruntMoveDelay),
            (nameof(ShortestGruntMoveDelay), ShortestGruntMoveDelay),
            (nameof(EnforcerFireDelay), EnforcerFireDelay),
            (nameof(SpheroidDropDelay), SpheroidDropDelay),
            (nameof(HulkMoveDelay), HulkMoveDelay),
            (nameof(BrainFireDelay), BrainFireDelay),
            (nameof(BrainMoveDelay), BrainMoveDelay),
            (nameof(TankFireDelay), TankFireDelay),
            (nameof(TankShellSpeed), TankShellSpeed),
            (nameof(QuarkDropDelay), QuarkDropDelay),
            (nameof(QuarkMaxSpeed), QuarkMaxSpeed),
            (nameof(TimeLimitInSeconds), TimeLimitInSeconds)
        ];
    }
}
