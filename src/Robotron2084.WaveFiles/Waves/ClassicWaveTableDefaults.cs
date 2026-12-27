using Robotron2084.Entities.Enemies.Electrodes.Models;

namespace Robotron2084.Waves;

/// <summary>
///     The waves of a one-player or two-player alternate CLASSIC game: the arcade's own table, for the recommended
///     difficulty.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRG23.ASM</c> <c>GETWV</c>, which reads the table
///             when a wave begins
///         </item>
///         <item>
///             Disassembly: the counts at <c>$2E24</c> and the settings at <c>$2C20</c>, read by
///             <c>$2B7C</c>
///         </item>
///     </list>
///     <para>
///         The values are copied from the arcade's ROM and checked against <c>ref/robowaves.md</c> (notes §11.1 and §11.2).
///     </para>
///     <para>
///         This is data. The game plays the waves in the table's file. This table is written to the file when the file is put back as it
///         came: by the game when the file cannot be loaded, and by the level editor when it is asked to. To change a wave, change the file.
///     </para>
/// </remarks>
public static class ClassicWaveTableDefaults
{
    /// <summary>The table, wave 1 first.</summary>
    public static readonly ClassicWaves Table = new(
        [
            new(1, GruntCount: 15, ElectrodeCount: 5, MommyCount: 1, DaddyCount: 1, MikeyCount: 0, HulkCount: 0, BrainCount: 0, SpheroidCount: 0, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 20, ShortestGruntMoveDelay: 9, EnforcerFireDelay: 30, SpheroidDropDelay: 30, HulkMoveDelay: 8,
                BrainFireDelay: 64, BrainMoveDelay: 8, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Star),
            new(2, GruntCount: 17, ElectrodeCount: 15, MommyCount: 1, DaddyCount: 1, MikeyCount: 1, HulkCount: 5, BrainCount: 0, SpheroidCount: 1, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 7, EnforcerFireDelay: 28, SpheroidDropDelay: 28, HulkMoveDelay: 8,
                BrainFireDelay: 64, BrainMoveDelay: 8, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Snowflake),
            new(3, GruntCount: 22, ElectrodeCount: 25, MommyCount: 2, DaddyCount: 2, MikeyCount: 2, HulkCount: 6, BrainCount: 0, SpheroidCount: 3, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 6, EnforcerFireDelay: 26, SpheroidDropDelay: 26, HulkMoveDelay: 7,
                BrainFireDelay: 64, BrainMoveDelay: 8, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Square),
            new(4, GruntCount: 34, ElectrodeCount: 25, MommyCount: 2, DaddyCount: 2, MikeyCount: 2, HulkCount: 7, BrainCount: 0, SpheroidCount: 4, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 5, EnforcerFireDelay: 24, SpheroidDropDelay: 24, HulkMoveDelay: 7,
                BrainFireDelay: 64, BrainMoveDelay: 8, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Triangle),
            new(5, GruntCount: 20, ElectrodeCount: 20, MommyCount: 15, DaddyCount: 0, MikeyCount: 1, HulkCount: 0, BrainCount: 15, SpheroidCount: 1, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 5, EnforcerFireDelay: 22, SpheroidDropDelay: 30, HulkMoveDelay: 7,
                BrainFireDelay: 64, BrainMoveDelay: 8, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Rectangle),
            new(6, GruntCount: 32, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 7, BrainCount: 0, SpheroidCount: 4, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 5, EnforcerFireDelay: 20, SpheroidDropDelay: 20, HulkMoveDelay: 7,
                BrainFireDelay: 40, BrainMoveDelay: 7, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Diamond),
            new(7, GruntCount: 0, ElectrodeCount: 0, MommyCount: 4, DaddyCount: 4, MikeyCount: 4, HulkCount: 12, BrainCount: 0, SpheroidCount: 0, QuarkCount: 10,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 5, EnforcerFireDelay: 18, SpheroidDropDelay: 18, HulkMoveDelay: 7,
                BrainFireDelay: 40, BrainMoveDelay: 7, TankFireDelay: 32, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.HollowSquare),
            new(8, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 18, SpheroidDropDelay: 16, HulkMoveDelay: 6,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Spiral),
            new(9, GruntCount: 60, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 4, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 16, SpheroidDropDelay: 18, HulkMoveDelay: 6,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Star),
            new(10, GruntCount: 25, ElectrodeCount: 20, MommyCount: 0, DaddyCount: 22, MikeyCount: 0, HulkCount: 0, BrainCount: 20, SpheroidCount: 1, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 25, HulkMoveDelay: 6,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.TwentyEightyFour),
            new(11, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 6,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Star),
            new(12, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 13, BrainCount: 0, SpheroidCount: 0, QuarkCount: 12,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 50, ElectrodeType: ClassicElectrodeType.Snowflake),
            new(13, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 30, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Square),
            new(14, GruntCount: 27, ElectrodeCount: 5, MommyCount: 5, DaddyCount: 5, MikeyCount: 5, HulkCount: 20, BrainCount: 0, SpheroidCount: 2, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 25, HulkMoveDelay: 5,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 16, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Triangle),
            new(15, GruntCount: 25, ElectrodeCount: 20, MommyCount: 0, DaddyCount: 0, MikeyCount: 22, HulkCount: 2, BrainCount: 20, SpheroidCount: 1, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 25, HulkMoveDelay: 5,
                BrainFireDelay: 38, BrainMoveDelay: 7, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Rectangle),
            new(16, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 3, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 38, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Diamond),
            new(17, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 14, BrainCount: 0, SpheroidCount: 0, QuarkCount: 12,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 36, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.HollowSquare),
            new(18, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 36, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Spiral),
            new(19, GruntCount: 70, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 3, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 18, HulkMoveDelay: 5,
                BrainFireDelay: 36, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Star),
            new(20, GruntCount: 25, ElectrodeCount: 20, MommyCount: 8, DaddyCount: 8, MikeyCount: 8, HulkCount: 2, BrainCount: 20, SpheroidCount: 2, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 20, HulkMoveDelay: 5,
                BrainFireDelay: 36, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 176, QuarkDropDelay: 15, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.TwentyEightyFour),
            new(21, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Star),
            new(22, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 15, BrainCount: 0, SpheroidCount: 0, QuarkCount: 12,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Snowflake),
            new(23, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Square),
            new(24, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 13, BrainCount: 0, SpheroidCount: 6, QuarkCount: 7,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Triangle),
            new(25, GruntCount: 25, ElectrodeCount: 20, MommyCount: 25, DaddyCount: 0, MikeyCount: 1, HulkCount: 1, BrainCount: 21, SpheroidCount: 1, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Rectangle),
            new(26, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 0,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 14, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 25, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 30, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Diamond),
            new(27, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 16, BrainCount: 0, SpheroidCount: 0, QuarkCount: 12,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 32, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.HollowSquare),
            new(28, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 15, SpheroidDropDelay: 14, HulkMoveDelay: 5,
                BrainFireDelay: 30, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 56, ElectrodeType: ClassicElectrodeType.Spiral),
            new(29, GruntCount: 75, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 4, BrainCount: 0, SpheroidCount: 5, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 15, SpheroidDropDelay: 18, HulkMoveDelay: 5,
                BrainFireDelay: 30, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Star),
            new(30, GruntCount: 25, ElectrodeCount: 20, MommyCount: 0, DaddyCount: 25, MikeyCount: 0, HulkCount: 1, BrainCount: 22, SpheroidCount: 1, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 25, HulkMoveDelay: 5,
                BrainFireDelay: 30, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 184, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.TwentyEightyFour),
            new(31, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 30, BrainMoveDelay: 6, TankFireDelay: 28, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Star),
            new(32, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 16, BrainCount: 0, SpheroidCount: 0, QuarkCount: 13,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 13, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 30, BrainMoveDelay: 6, TankFireDelay: 26, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Snowflake),
            new(33, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 26, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Square),
            new(34, GruntCount: 30, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 25, BrainCount: 0, SpheroidCount: 2, QuarkCount: 2,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 26, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Triangle),
            new(35, GruntCount: 27, ElectrodeCount: 15, MommyCount: 0, DaddyCount: 0, MikeyCount: 25, HulkCount: 2, BrainCount: 23, SpheroidCount: 1, QuarkCount: 2,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 25, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 26, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Rectangle),
            new(36, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 2,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 26, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Diamond),
            new(37, GruntCount: 0, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 16, BrainCount: 0, SpheroidCount: 0, QuarkCount: 14,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 24, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.HollowSquare),
            new(38, GruntCount: 35, ElectrodeCount: 25, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 8, BrainCount: 0, SpheroidCount: 5, QuarkCount: 2,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 12, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 12, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 24, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Spiral),
            new(39, GruntCount: 80, ElectrodeCount: 0, MommyCount: 3, DaddyCount: 3, MikeyCount: 3, HulkCount: 6, BrainCount: 0, SpheroidCount: 5, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 15, ShortestGruntMoveDelay: 4, EnforcerFireDelay: 14, SpheroidDropDelay: 18, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 24, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.Star),
            new(40, GruntCount: 30, ElectrodeCount: 15, MommyCount: 10, DaddyCount: 10, MikeyCount: 10, HulkCount: 2, BrainCount: 25, SpheroidCount: 1, QuarkCount: 1,
                MaxEnforcersPerSpheroid: 5, MaxTanksPerQuark: 5, GruntMoveDelay: 3, ShortestGruntMoveDelay: 3, EnforcerFireDelay: 14, SpheroidDropDelay: 20, HulkMoveDelay: 5,
                BrainFireDelay: 25, BrainMoveDelay: 6, TankFireDelay: 24, TankShellSpeed: 192, QuarkDropDelay: 14, QuarkMaxSpeed: 60, ElectrodeType: ClassicElectrodeType.TwentyEightyFour)
        ],
        20);
}
