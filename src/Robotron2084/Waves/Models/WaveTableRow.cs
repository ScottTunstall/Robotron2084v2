using Robotron2084.Entities.Enemies.Electrodes.Models;

namespace Robotron2084.Waves.Models;

/// <summary>One row of the arcade's wave table: how many of each robot a wave has, and how fast and how often they act.</summary>
/// <remarks>
///     The values are the ones the arcade stores for the recommended difficulty. <see cref="DifficultyTuning" />
///     moves them for other settings.
/// </remarks>
/// <param name="ResolvedWave">The wave this row is for, from 1 to the table's last. Later waves repeat the ones at the end of the table.</param>
/// <param name="GruntCount">How many grunts the wave starts with.</param>
/// <param name="ElectrodeCount">How many electrodes the wave starts with.</param>
/// <param name="MommyCount">How many Mommies the wave starts with.</param>
/// <param name="DaddyCount">How many Daddies the wave starts with.</param>
/// <param name="MikeyCount">How many Mikeys the wave starts with.</param>
/// <param name="HulkCount">How many hulks the wave starts with.</param>
/// <param name="BrainCount">How many brains the wave starts with.</param>
/// <param name="SpheroidCount">How many spheroids the wave starts with.</param>
/// <param name="QuarkCount">How many quarks the wave starts with.</param>
/// <param name="BerzerkRobotCount">How many of the author's own Berzerk robots the wave starts with (port only).</param>
/// <param name="GruntReserveCount">How many grunts the wave holds back to come in through the doors (port only, notes §157).</param>
/// <param name="SpheroidReserveCount">How many spheroids the wave holds back to come in through the doors (port only).</param>
/// <param name="QuarkReserveCount">How many quarks the wave holds back to come in through the doors (port only).</param>
/// <param name="BerzerkRobotReserveCount">How many Berzerk robots the wave holds back to come in through the doors (port only).</param>
/// <param name="BerzerkSpeak">Whether the Berzerk robots' speech is on (port only).</param>
/// <param name="GorfSpeak">Whether Gorf's speech is on (port only).</param>
/// <param name="EvilOttos">Whether the EvilOttos come in to hurry the players up (port only, notes §167).</param>
/// <param name="XmasTreeElectrodes">Whether the electrodes are Christmas trees in December (port only, notes §168).</param>
/// <param name="Openings">How many doors open each time the robots the wave holds back come in (port only, notes §157).</param>
/// <param name="MaxDropsX2">
///     Twice the most that a spheroid or quark may drop. Each picks a random number up to this and drops
///     half of it, rounded up.
/// </param>
/// <param name="GruntMoveDelay">The longest a grunt waits between moves, in beats. A smaller number is a faster grunt.</param>
/// <param name="GruntSpeedFloor">The fewest beats that the grunts' speed-ups may bring a grunt's longest wait down to.</param>
/// <param name="EnforcerFireDelay">How long an enforcer waits between sparks. A smaller number is faster fire.</param>
/// <param name="SpheroidDropDelay">
///     How long a spheroid waits before dropping an enforcer. A smaller number is a quicker
///     drop.
/// </param>
/// <param name="HulkBeatIntervalArcadeFrames">
///     How many fiftieths of a second pass between a hulk's beats. A smaller number is
///     a faster hulk.
/// </param>
/// <param name="BrainFireDelay">The longest a brain waits between cruise missiles, in beats.</param>
/// <param name="BrainBeatWaitArcadeFrames">
///     How many fiftieths of a second there are from one of a brain's beats to the next. A smaller number is
///     a faster brain.
/// </param>
/// <param name="TankFireDelay">How many beats a tank waits between shells. A smaller number is faster fire.</param>
/// <param name="ShellSpeed">How fast tank shells fly. A bigger number is a faster shell.</param>
/// <param name="QuarkDropDelay">How long a quark waits before dropping a tank. A smaller number is a quicker drop.</param>
/// <param name="QuarkMaxSpeed">How fast a quark may drift. A bigger number is a faster quark.</param>
/// <param name="ElectrodeType">Which type of electrode the wave has (port only, notes §177).</param>
/// <param name="IsSpecialWave">Whether the wave is a special one, to reward or to frighten the players (port only, notes §177).</param>
/// <param name="SayBonusWave">Whether the Berzerk robot says "BONUS WAVE" as the wave starts, with the words on the playfield (port only, notes §177).</param>
/// <param name="TimeLimitInSeconds">How many seconds the wave lasts at the most, or 0 for as long as it takes (port only, notes §177).</param>
/// <param name="XmasPresentElectrodes">Whether some of the Christmas trees are presents instead, at random (port only, notes §168).</param>
public sealed record WaveTableRow(
    int ResolvedWave,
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
    bool GorfSpeak,
    bool EvilOttos,
    bool XmasTreeElectrodes,
    int MaxDropsX2,
    int GruntMoveDelay,
    int GruntSpeedFloor,
    int EnforcerFireDelay,
    int SpheroidDropDelay,
    int HulkBeatIntervalArcadeFrames,
    int BrainFireDelay,
    int BrainBeatWaitArcadeFrames,
    int TankFireDelay,
    int ShellSpeed,
    int QuarkDropDelay,
    int QuarkMaxSpeed,
    ElectrodeType ElectrodeType,
    bool IsSpecialWave,
    bool SayBonusWave,
    int TimeLimitInSeconds,
    bool XmasPresentElectrodes);
