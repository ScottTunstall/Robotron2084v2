using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Session.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Waves.Models;

/// <summary>Everything that makes one wave what it is: how many of each robot it has, and how fast and how often they act.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads the wave's
///             counts and settings when a wave begins
///         </item>
///         <item>
///             Disassembly: <c>INITIALISE_SETTINGS_AND_OBJECT_COUNTS_FOR_CURRENT_PLAYER_WAVE</c>
///             (<c>$2B7C</c>)
///         </item>
///         <item>The values come from the wave table for the game style and game mode (<see cref="Waves.WaveTables" />, notes §11).</item>
///         <item>A parameter left out gets a value that a hand-built wave in a test can use.</item>
///         <item>Times are counted in fiftieths of a second, and the port turns them into its own ticks where they are used.</item>
///     </list>
/// </remarks>
/// <param name="WaveNumber">The wave's number, counted from 1.</param>
/// <param name="GruntCount">How many grunts the wave starts with, on the field.</param>
/// <param name="ElectrodeCount">How many electrodes.</param>
/// <param name="MommyCount">How many Mommies.</param>
/// <param name="DaddyCount">How many Daddies.</param>
/// <param name="MikeyCount">How many Mikeys.</param>
/// <param name="HulkCount">How many hulks.</param>
/// <param name="BrainCount">How many brains.</param>
/// <param name="SpheroidCount">How many spheroids.</param>
/// <param name="QuarkCount">How many quarks.</param>
/// <param name="MaxDropsX2">
///     The arcade's <c>ENFNUM</c>: a spheroid or quark picks a random number up to it and drops half of it, rounded up.
/// </param>
/// <param name="MaxEnforcersPerSpheroid">The most enforcers a spheroid may drop, kept in step with <paramref name="MaxDropsX2" />.</param>
/// <param name="MaxTanksPerQuark">The most tanks a quark may drop, kept in step with <paramref name="MaxDropsX2" />.</param>
/// <param name="GruntMoveDelay">The most beats a grunt waits between steps.</param>
/// <param name="GruntSpeedFloor">The fewest beats a grunt's wait can be cut down to as the wave goes on.</param>
/// <param name="EnforcerFireDelay">The most fire beats an enforcer waits between sparks (<see cref="Robotron2084.Tuning.EnforcerTuning.FireBeatIntervalTicks" />).</param>
/// <param name="SpheroidDropDelay">The most beats a spheroid waits before it drops an enforcer.</param>
/// <param name="HulkBeatIntervalArcadeFrames">How long it is from one of a hulk's beats to the next, in arcade frames.</param>
/// <param name="BrainFireDelay">The longest a brain waits between cruise missiles, in beats.</param>
/// <param name="BrainBeatIntervalArcadeFrames">How long it is from one of a brain's beats to the next, in arcade frames.</param>
/// <param name="TankFireDelay">How many beats a tank waits between shots.</param>
/// <param name="TankShellSpeed">The wave's shell setting. A bigger number is a faster shell.</param>
/// <param name="QuarkDropDelay">The most beats a quark waits between tank drops.</param>
/// <param name="QuarkMaxSpeed">A quark's top drifting speed.</param>
/// <param name="TankCount">
///     The tanks already on the field when a life starts. The wave table never has any, because quarks drop them, but a
///     death keeps the ones that were alive (notes §134).
/// </param>
/// <param name="BerzerkRobotCount">How many of the author's own Berzerk robots the wave has. No wave has any yet.</param>
/// <param name="EnableBerzerkSpeak">
///     Whether the Berzerk robot speaks on this wave. Only a <see cref="GameStyle.Extended" /> wave can have it on; a
///     <see cref="GameStyle.Classic" /> wave always has it off.
/// </param>
/// <param name="Openings">
///     How many doors open in the playfield's walls each time robots are let in through them (port only, notes §157). Only
///     the two-player simultaneous game's tables have any (<see cref="Waves.WaveTables" />).
/// </param>
/// <param name="GruntReserveCount">
///     How many grunts the wave holds back, to come in later through the doors (port only, notes §157). A CLASSIC
///     one-player or two-player alternate wave never holds any back.
/// </param>
/// <param name="SpheroidReserveCount">How many spheroids the wave holds back for the doors.</param>
/// <param name="QuarkReserveCount">How many quarks the wave holds back for the doors.</param>
/// <param name="TankReserveCount">
///     How many tanks the wave holds back for the doors. The wave tables have none, but a death keeps the ones still held
///     back.
/// </param>
/// <param name="BerzerkRobotReserveCount">How many Berzerk robots the wave holds back for the doors.</param>
/// <param name="RobotsPerDoor">
///     The most robots that come through a door each time it opens. The difficulty setting gives it
///     (<see cref="DoorwayDifficulty" />).
/// </param>
/// <param name="IsEarnedBonusWave">
///     Whether this is the bonus wave that the players earn (port only, <see cref="BonusWaveTable" />), which is not in a wave table.
///     <paramref name="WaveNumber" /> is then the number of the ordinary wave that comes after it.
/// </param>
/// <param name="EnableEvilOttos">
///     Whether the EvilOttos come in to hurry the players up when few robots are left (port only, notes §167). No wave table says
///     so: every <see cref="GameStyle.Extended" /> wave has it on but the special ones (<paramref name="IsSpecialWave" />).
/// </param>
/// <param name="EnableXmasTreeElectrodes">
///     Whether the electrodes are Christmas trees (port only, notes §168). No wave table says so:
///     <see cref="XmasElectrodeSeason" /> switches it on in December.
/// </param>
/// <param name="ElectrodeVariant">Which of the arcade's shapes the electrodes are, from 0, or null for the one the arcade has on a wave with this number (notes §181).</param>
/// <param name="IndestructibleElectrodeType">
///     Which electrodes that nothing can destroy the wave has instead of the arcade's, or null when it has the arcade's (port
///     only, notes §177). Only a <see cref="GameStyle.Extended" /> wave can have them.
/// </param>
/// <param name="IsSpecialWave">
///     Whether the wave is a special one, there to reward the players or to frighten them (port only, notes §177). Nobody is a
///     chicken for the family left behind on one. It is not the same as an earned bonus wave (<paramref name="IsEarnedBonusWave" />).
/// </param>
/// <param name="SayBonusWave">
///     Whether the Berzerk robot says "BONUS WAVE" as the wave starts, with the words on the playfield (port only, notes
///     §177). A player who comes back to the wave after a death does not get it again.
/// </param>
/// <param name="TimeLimitInSeconds">How many seconds the wave lasts at the most, or 0 for as long as it takes (port only, notes §177).</param>
/// <param name="EnableXmasPresentElectrodes">
///     Whether some of the Christmas trees are presents instead, at random (port only, notes §168). Only a
///     <see cref="GameStyle.Extended" /> wave can have it on. <see cref="XmasElectrodeSeason" /> switches it on in December.
/// </param>
public sealed record WaveParams(
    int WaveNumber,
    int GruntCount = 0,
    int ElectrodeCount = 0,
    int MommyCount = 0,
    int DaddyCount = 0,
    int MikeyCount = 0,
    int HulkCount = 0,
    int BrainCount = 0,
    int SpheroidCount = 0,
    int QuarkCount = 0,
    int MaxDropsX2 = 10,
    int MaxEnforcersPerSpheroid = 5,
    int MaxTanksPerQuark = 5,
    int GruntMoveDelay = 15,
    int GruntSpeedFloor = 4,
    int EnforcerFireDelay = 24,
    int SpheroidDropDelay = 24,
    int HulkBeatIntervalArcadeFrames = 7,
    int BrainFireDelay = 40,
    int BrainBeatIntervalArcadeFrames = 8,
    int TankFireDelay = 32,
    int TankShellSpeed = 176,
    int QuarkDropDelay = 16,
    int QuarkMaxSpeed = 50,
    int TankCount = 0,
    int BerzerkRobotCount = 0,
    bool EnableBerzerkSpeak = false,
    int Openings = 0,
    int GruntReserveCount = 0,
    int SpheroidReserveCount = 0,
    int QuarkReserveCount = 0,
    int TankReserveCount = 0,
    int BerzerkRobotReserveCount = 0,
    int RobotsPerDoor = DoorwayTuning.RobotsPerDoor,
    bool IsEarnedBonusWave = false,
    bool EnableEvilOttos = false,
    bool EnableXmasTreeElectrodes = false,
    int? ElectrodeVariant = null,
    ExtendedElectrodeType? IndestructibleElectrodeType = null,
    bool IsSpecialWave = false,
    bool SayBonusWave = false,
    int TimeLimitInSeconds = 0,
    bool EnableXmasPresentElectrodes = false)
{
    /// <summary>Makes the parameters for a wave from the CLASSIC wave table's row. Everything the arcade does not have keeps its default, which is off.</summary>
    /// <param name="waveNumber">The wave number.</param>
    /// <param name="waveTableRow">The wave table's row for it.</param>
    /// <remarks>
    ///     <c>MaxEnforcersPerSpheroid</c> and <c>MaxTanksPerQuark</c> are kept in step with <c>MaxDropsX2</c>, for
    ///     anything that still reads them.
    /// </remarks>
    public static WaveParams CreateFromWave(int waveNumber, ClassicWaveTableRow waveTableRow)
    {
        return new WaveParams(
            waveNumber,
            waveTableRow.GruntCount,
            waveTableRow.ElectrodeCount,
            waveTableRow.MommyCount,
            waveTableRow.DaddyCount,
            waveTableRow.MikeyCount,
            waveTableRow.HulkCount,
            waveTableRow.BrainCount,
            waveTableRow.SpheroidCount,
            waveTableRow.QuarkCount,
            waveTableRow.MaxDropsX2,
            (waveTableRow.MaxDropsX2 + 1) / 2,
            (waveTableRow.MaxDropsX2 + 1) / 2,
            waveTableRow.GruntMoveDelay,
            waveTableRow.GruntSpeedFloor,
            waveTableRow.EnforcerFireDelay,
            waveTableRow.SpheroidDropDelay,
            waveTableRow.HulkBeatIntervalArcadeFrames,
            waveTableRow.BrainFireDelay,
            waveTableRow.BrainBeatIntervalArcadeFrames,
            waveTableRow.TankFireDelay,
            waveTableRow.TankShellSpeed,
            waveTableRow.QuarkDropDelay,
            waveTableRow.QuarkMaxSpeed,
            ElectrodeVariant: (int)waveTableRow.ElectrodeType);
    }

    /// <summary>Makes the parameters for a wave from an EXTENDED wave table's row.</summary>
    /// <param name="waveNumber">The wave number.</param>
    /// <param name="waveTableRow">The wave table's row for it.</param>
    /// <remarks>
    ///     <c>MaxEnforcersPerSpheroid</c> and <c>MaxTanksPerQuark</c> are kept in step with <c>MaxDropsX2</c>, for
    ///     anything that still reads them.
    /// </remarks>
    public static WaveParams CreateFromWave(int waveNumber, ExtendedWaveTableRow waveTableRow)
    {
        var indestructibleElectrodeTypeRow = IndestructibleElectrodeTypes.Find(waveTableRow.ElectrodeType);
        int? electrodeVariant = null;
        if (indestructibleElectrodeTypeRow is null)
            electrodeVariant = (int)waveTableRow.ElectrodeType;

        return new WaveParams(
            waveNumber,
            waveTableRow.GruntCount,
            waveTableRow.ElectrodeCount,
            waveTableRow.MommyCount,
            waveTableRow.DaddyCount,
            waveTableRow.MikeyCount,
            waveTableRow.HulkCount,
            waveTableRow.BrainCount,
            waveTableRow.SpheroidCount,
            waveTableRow.QuarkCount,
            waveTableRow.MaxDropsX2,
            (waveTableRow.MaxDropsX2 + 1) / 2,
            (waveTableRow.MaxDropsX2 + 1) / 2,
            waveTableRow.GruntMoveDelay,
            waveTableRow.GruntSpeedFloor,
            waveTableRow.EnforcerFireDelay,
            waveTableRow.SpheroidDropDelay,
            waveTableRow.HulkBeatIntervalArcadeFrames,
            waveTableRow.BrainFireDelay,
            waveTableRow.BrainBeatIntervalArcadeFrames,
            waveTableRow.TankFireDelay,
            waveTableRow.TankShellSpeed,
            waveTableRow.QuarkDropDelay,
            waveTableRow.QuarkMaxSpeed,
            BerzerkRobotCount: waveTableRow.BerzerkRobotCount,
            EnableBerzerkSpeak: waveTableRow.BerzerkSpeak,
            Openings: waveTableRow.Openings,
            GruntReserveCount: waveTableRow.GruntReserveCount,
            SpheroidReserveCount: waveTableRow.SpheroidReserveCount,
            QuarkReserveCount: waveTableRow.QuarkReserveCount,
            BerzerkRobotReserveCount: waveTableRow.BerzerkRobotReserveCount,
            EnableEvilOttos: !waveTableRow.IsSpecialWave,
            ElectrodeVariant: electrodeVariant,
            IndestructibleElectrodeType: indestructibleElectrodeTypeRow?.ElectrodeType,
            IsSpecialWave: waveTableRow.IsSpecialWave,
            SayBonusWave: waveTableRow.IsBonusWave,
            TimeLimitInSeconds: waveTableRow.TimeLimitInSeconds);
    }
}
