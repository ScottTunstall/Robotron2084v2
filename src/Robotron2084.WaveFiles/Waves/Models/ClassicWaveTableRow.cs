using Robotron2084.Entities.Enemies.Electrodes.Models;

namespace Robotron2084.Waves.Models;

/// <summary>One wave of a CLASSIC game, as the arcade's own wave table has it: how many of each robot, and how fast and how often they act.</summary>
/// <remarks>
///     This is finished. Nothing more may be added to it, and it has nothing in common with <see cref="ExtendedWaveTableRow" />, so that
///     nothing done for EXTENDED can change the arcade's game.
///     The values are the ones for the recommended difficulty. <c>DifficultyTuning</c> moves them for other settings.
///     <list type="bullet">
///         <item>Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads a wave's counts and settings when it begins.</item>
///         <item>Disassembly: the counts at <c>$2E24</c> and the settings at <c>$2C20</c>. Each setting below names where the arcade keeps it.</item>
///     </list>
/// </remarks>
/// <param name="WaveNumber">The wave this row is for, from 1 to the table's last. Later waves repeat the ones at the end of the table.</param>
/// <param name="GruntCount">How many grunts the wave starts with.</param>
/// <param name="ElectrodeCount">How many electrodes the wave starts with.</param>
/// <param name="MommyCount">How many Mommies the wave starts with.</param>
/// <param name="DaddyCount">How many Daddies the wave starts with.</param>
/// <param name="MikeyCount">How many Mikeys the wave starts with.</param>
/// <param name="HulkCount">How many hulks the wave starts with.</param>
/// <param name="BrainCount">How many brains the wave starts with.</param>
/// <param name="SpheroidCount">How many spheroids the wave starts with.</param>
/// <param name="QuarkCount">How many quarks the wave starts with.</param>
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
/// <param name="ElectrodeType">
///     Which of the arcade's electrodes the wave has. The arcade works it out from the wave's number, and does not keep it with the counts.
///     Original source: <c>RRG23.ASM</c> <c>GTWCOL</c>. Disassembly: the table at <c>ELECTRODE_ANIMATION_FRAME_METADATA_OFFSET_TABLE</c>.
/// </param>
public sealed record ClassicWaveTableRow(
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
    ClassicElectrodeType ElectrodeType)
{
    /// <summary>
    ///     Gets what is wrong with the wave: numbers that are too small or too big (<see cref="ClassicWaveLimits" />), too much on the
    ///     playfield at once, or nothing for the player to kill.
    /// </summary>
    /// <returns>The problems, or nothing when the wave can be played.</returns>
    public IReadOnlyList<WaveProblem> GetProblems()
    {
        var limitProblems = WaveChecks.GetLimitProblems(GetNumbers(), ClassicWaveLimits.Get);
        if (limitProblems.Count > 0)
            return limitProblems;

        var familyCount = MommyCount + DaddyCount + MikeyCount;
        var countOfEnemiesWhoMustDie = GruntCount + BrainCount + SpheroidCount + QuarkCount;
        List<WaveProblem> problems = [];
        problems.AddRange(WaveChecks.GetFamilyProblems(familyCount, ClassicWaveLimits.MostFamilyMembers, [nameof(MommyCount), nameof(DaddyCount), nameof(MikeyCount)]));
        problems.AddRange(WaveChecks.GetCrowdingProblems(countOfEnemiesWhoMustDie + HulkCount + ElectrodeCount + familyCount, ClassicWaveLimits.MostOnPlayfieldAtStart,
        [
            nameof(GruntCount), nameof(ElectrodeCount), nameof(MommyCount), nameof(DaddyCount), nameof(MikeyCount), nameof(HulkCount),
            nameof(BrainCount), nameof(SpheroidCount), nameof(QuarkCount)
        ]));
        if (countOfEnemiesWhoMustDie == 0)
            problems.Add(new WaveProblem("The wave would end at once. It needs a robot that can be killed (not only hulks).",
                [nameof(GruntCount), nameof(BrainCount), nameof(SpheroidCount), nameof(QuarkCount)]));

        return problems;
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
            (nameof(QuarkMaxSpeed), QuarkMaxSpeed)
        ];
    }
}
