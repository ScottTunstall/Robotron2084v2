using static Robotron2084.Entities.Enemies.Electrodes.Models.ElectrodeType;

namespace Robotron2084.Waves;

/// <summary>
///     The waves of a two-player simultaneous EXTENDED game. Port only: the arcade has no two-player simultaneous game. It
///     starts as a copy of the arcade's (<see cref="ClassicWaveTable" />) with doors (notes §157), and is changed on its own.
/// </summary>
/// <remarks>
///     The arcade's forty waves are all here, in order, with a bonus room put in after each of the seven tank waves. The bonus
///     rooms are waves 8, 14, 20, 26, 32, 38 and 44. Every column has ten waves to a line, so a bonus room's numbers are the
///     eighth in the first line, the fourth in the second, and so on.
/// </remarks>
public static class TwoPlayerSimultaneousExtendedWaveTable
{
    /// <summary>The table, wave 1 first in every column.</summary>
    public static readonly WaveTable Table = new()
    {
        WaveCount = 47,
        RepeatedCount = 24,
        WholeFamilyRescuesForBonusWave = 3,
        Grunts =
        [
            15, 17, 22, 34, 20, 32, 0, 0, 35, 60,
            25, 35, 0, 0, 35, 27, 25, 35, 0, 0,
            35, 70, 25, 35, 0, 0, 35, 0, 25, 35,
            0, 0, 35, 75, 25, 35, 0, 0, 35, 30,
            27, 35, 0, 0, 35, 80, 30
        ],
        GruntsReserve =
        [
            0, 17, 22, 34, 20, 32, 0, 0, 35, 60,
            25, 35, 0, 0, 35, 27, 25, 35, 0, 0,
            35, 70, 25, 35, 0, 0, 35, 0, 25, 35,
            0, 0, 35, 75, 25, 35, 0, 0, 35, 30,
            27, 35, 0, 0, 35, 80, 30
        ],
        Electrodes =
        [
            5, 15, 25, 25, 20, 25, 0, 20, 25, 0,
            20, 25, 0, 20, 25, 5, 20, 25, 0, 20,
            25, 0, 20, 25, 0, 20, 25, 0, 20, 25,
            0, 20, 25, 0, 20, 25, 0, 20, 25, 0,
            15, 25, 0, 20, 25, 0, 15
        ],
        ElectrodeTypes =
        [
            Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Block, Ordinary, Ordinary,
            Ordinary, Ordinary, Ordinary, Block, Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Block,
            Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Block, Ordinary, Ordinary, Ordinary, Ordinary,
            Ordinary, Block, Ordinary, Ordinary, Ordinary, Ordinary, Ordinary, Block, Ordinary, Ordinary,
            Ordinary, Ordinary, Ordinary, Block, Ordinary, Ordinary, Ordinary
        ],
        IsSpecialWave =
        [
            false, false, false, false, false, false, false, true, false, false,
            false, false, false, true, false, false, false, false, false, true,
            false, false, false, false, false, true, false, false, false, false,
            false, true, false, false, false, false, false, true, false, false,
            false, false, false, true, false, false, false
        ],
        SayBonusWave =
        [
            false, false, false, false, false, false, false, true, false, false,
            false, false, false, true, false, false, false, false, false, true,
            false, false, false, false, false, true, false, false, false, false,
            false, true, false, false, false, false, false, true, false, false,
            false, false, false, true, false, false, false
        ],
        TimeLimitInSeconds =
        [
            0, 0, 0, 0, 0, 0, 0, 30, 0, 0,
            0, 0, 0, 30, 0, 0, 0, 0, 0, 30,
            0, 0, 0, 0, 0, 30, 0, 0, 0, 0,
            0, 30, 0, 0, 0, 0, 0, 30, 0, 0,
            0, 0, 0, 30, 0, 0, 0
        ],
        Mommies =
        [
            1, 1, 2, 2, 15, 3, 4, 14, 3, 3,
            0, 3, 3, 14, 3, 5, 0, 3, 3, 14,
            3, 3, 8, 3, 3, 14, 3, 3, 25, 3,
            3, 14, 3, 3, 0, 3, 3, 14, 3, 3,
            0, 3, 3, 14, 3, 3, 10
        ],
        Daddies =
        [
            1, 1, 2, 2, 0, 3, 4, 12, 3, 3,
            22, 3, 3, 12, 3, 5, 0, 3, 3, 12,
            3, 3, 8, 3, 3, 12, 3, 3, 0, 3,
            3, 12, 3, 3, 25, 3, 3, 12, 3, 3,
            0, 3, 3, 12, 3, 3, 10
        ],
        Mikeys =
        [
            0, 1, 2, 2, 1, 3, 4, 14, 3, 3,
            0, 3, 3, 14, 3, 5, 22, 3, 3, 14,
            3, 3, 8, 3, 3, 14, 3, 3, 1, 3,
            3, 14, 3, 3, 0, 3, 3, 14, 3, 3,
            25, 3, 3, 14, 3, 3, 10
        ],
        Hulks =
        [
            0, 5, 6, 7, 0, 7, 12, 0, 8, 4,
            0, 8, 13, 0, 8, 20, 2, 3, 14, 0,
            8, 3, 2, 8, 15, 0, 8, 13, 1, 8,
            16, 0, 8, 4, 1, 8, 16, 0, 8, 25,
            2, 8, 16, 0, 8, 6, 2
        ],
        Brains =
        [
            0, 0, 0, 0, 15, 0, 0, 0, 0, 0,
            20, 0, 0, 0, 0, 0, 20, 0, 0, 0,
            0, 0, 20, 0, 0, 0, 0, 0, 21, 0,
            0, 0, 0, 0, 22, 0, 0, 0, 0, 0,
            23, 0, 0, 0, 0, 0, 25
        ],
        Spheroids =
        [
            0, 1, 3, 4, 1, 4, 0, 0, 5, 5,
            1, 5, 0, 0, 5, 2, 1, 5, 0, 0,
            5, 5, 2, 5, 0, 0, 5, 6, 1, 5,
            0, 0, 5, 5, 1, 5, 0, 0, 5, 2,
            1, 5, 0, 0, 5, 5, 1
        ],
        SpheroidsReserve =
        [
            0, 1, 3, 4, 1, 4, 0, 0, 5, 5,
            1, 5, 0, 0, 5, 2, 1, 5, 0, 0,
            5, 5, 2, 5, 0, 0, 5, 6, 1, 5,
            0, 0, 5, 5, 1, 5, 0, 0, 5, 2,
            1, 5, 0, 0, 5, 5, 1
        ],
        Quarks =
        [
            0, 0, 0, 0, 0, 0, 10, 0, 0, 0,
            0, 0, 12, 0, 0, 0, 0, 0, 12, 0,
            0, 0, 0, 0, 12, 0, 0, 7, 0, 0,
            12, 0, 1, 1, 1, 1, 13, 0, 1, 2,
            2, 2, 14, 0, 2, 1, 1
        ],
        QuarksReserve =
        [
            0, 0, 0, 0, 0, 0, 10, 0, 0, 0,
            0, 0, 12, 0, 0, 0, 0, 0, 12, 0,
            0, 0, 0, 0, 12, 0, 0, 7, 0, 0,
            12, 0, 1, 1, 1, 1, 13, 0, 1, 2,
            2, 2, 14, 0, 2, 1, 1
        ],
        BerzerkRobots =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0
        ],
        BerzerkRobotsReserve =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0
        ],
        Openings =
        [
            0, 1, 1, 1, 1, 1, 1, 0, 1, 1,
            2, 2, 2, 0, 2, 2, 2, 2, 2, 0,
            2, 2, 4, 4, 4, 0, 4, 4, 4, 4,
            4, 0, 4, 4, 4, 4, 4, 0, 4, 4,
            4, 4, 4, 0, 4, 4, 4
        ],
        BerzerkSpeak =
        [
            true, true, true, true, false, true, false, false, true, true,
            false, true, false, false, true, true, false, true, false, false,
            true, true, false, true, false, false, true, false, false, true,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false
        ],
        GorfSpeak =
        [
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false
        ],
        EvilOttos =
        [
            true, true, true, true, true, true, true, false, true, true,
            true, true, true, false, true, true, true, true, true, false,
            true, true, true, true, true, false, true, true, true, true,
            true, false, true, true, true, true, true, false, true, true,
            true, true, true, false, true, true, true
        ],
        XmasTreeElectrodes =
        [
            true, true, true, true, true, true, true, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false
        ],
        XmasPresentElectrodes =
        [
            true, true, true, true, true, true, true, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false
        ],
        MaxDropsX2 =
        [
            10, 10, 10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 11, 11, 11, 11, 11, 11, 11,
            11, 11, 11, 11, 11, 11, 11, 11, 11, 11,
            11, 11, 11, 11, 11, 11, 11
        ],
        GruntMoveDelay =
        [
            20, 15, 15, 15, 15, 15, 15, 15, 15, 15,
            15, 14, 14, 14, 14, 14, 14, 13, 13, 13,
            13, 13, 13, 14, 14, 14, 14, 14, 14, 14,
            13, 13, 13, 13, 13, 13, 13, 13, 12, 12,
            12, 12, 12, 12, 12, 15, 3
        ],
        GruntSpeedFloor =
        [
            9, 7, 6, 5, 5, 5, 5, 5, 4, 4,
            4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
            4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
            3, 3, 3, 4, 3, 3, 3, 3, 3, 3,
            3, 3, 3, 3, 3, 4, 3
        ],
        EnforcerFireDelay =
        [
            30, 28, 26, 24, 22, 20, 18, 18, 18, 16,
            14, 14, 14, 14, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 15, 15, 15, 15, 15, 15, 15,
            15, 15, 15, 15, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 14, 14, 14
        ],
        SpheroidDropDelay =
        [
            30, 28, 26, 24, 30, 20, 18, 18, 16, 18,
            25, 12, 12, 12, 12, 25, 25, 12, 12, 12,
            12, 18, 20, 14, 14, 14, 14, 14, 14, 25,
            14, 14, 14, 18, 25, 12, 12, 12, 12, 12,
            25, 12, 12, 12, 12, 18, 20
        ],
        HulkBeatIntervalArcadeFrames =
        [
            8, 8, 7, 7, 7, 7, 7, 7, 6, 6,
            6, 6, 5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5
        ],
        BrainFireDelay =
        [
            64, 64, 64, 64, 64, 40, 40, 40, 38, 38,
            38, 38, 38, 38, 38, 38, 38, 38, 36, 36,
            36, 36, 36, 32, 32, 32, 32, 32, 32, 32,
            32, 32, 30, 30, 30, 30, 30, 30, 25, 25,
            25, 25, 25, 25, 25, 25, 25
        ],
        BrainBeatWaitArcadeFrames =
        [
            8, 8, 8, 8, 8, 7, 7, 7, 7, 7,
            7, 7, 7, 7, 7, 7, 7, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6
        ],
        TankFireDelay =
        [
            32, 32, 32, 32, 32, 32, 32, 32, 30, 30,
            30, 30, 30, 30, 30, 28, 28, 28, 28, 28,
            28, 28, 28, 30, 30, 30, 30, 30, 30, 30,
            28, 28, 28, 28, 28, 28, 26, 26, 26, 26,
            26, 26, 24, 24, 24, 24, 24
        ],
        ShellSpeed =
        [
            176, 176, 176, 176, 176, 176, 176, 176, 176, 176,
            176, 176, 176, 176, 176, 176, 176, 176, 176, 176,
            176, 176, 176, 184, 184, 184, 184, 184, 184, 184,
            184, 184, 184, 184, 184, 192, 192, 192, 192, 192,
            192, 192, 192, 192, 192, 192, 192
        ],
        QuarkDropDelay =
        [
            16, 16, 16, 16, 16, 16, 16, 16, 16, 16,
            16, 16, 16, 16, 16, 16, 15, 15, 15, 15,
            15, 15, 15, 14, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 14, 14, 14
        ],
        QuarkMaxSpeed =
        [
            50, 50, 50, 50, 50, 50, 50, 50, 50, 50,
            50, 50, 50, 50, 56, 56, 56, 56, 56, 56,
            56, 56, 56, 56, 56, 56, 56, 56, 56, 56,
            56, 56, 56, 60, 60, 60, 60, 60, 60, 60,
            60, 60, 60, 60, 60, 60, 60
        ]
    };
}
