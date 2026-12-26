namespace Robotron2084.Waves;

/// <summary>
///     The waves of a two-player simultaneous EXTENDED game. Port only: the arcade has no two-player simultaneous game. It
///     starts as a copy of the arcade's (<see cref="ClassicWaveTable" />) with doors (notes §157) and seven Terminator waves put in between the
///     others (notes §175), and is changed on its own.
/// </summary>
public static class TwoPlayerSimultaneousExtendedWaveTable
{
    /// <summary>The table, wave 1 first in every column.</summary>
    public static readonly WaveTable Table = new()
    {
        WaveCount = 47,
        RepeatedCount = 23,
        WholeFamilyRescuesForBonusWave = 3,
        Grunts =
        [
            15, 17, 22, 34, 20, 32, 0, 0, 35, 60, 25, 35, 0, 0, 35, 27, 25, 0, 35, 0,
            35, 70, 0, 25, 35, 0, 35, 0, 0, 25, 35, 0, 0, 35, 75, 25, 35, 0, 0, 35,
            30, 27, 35, 0, 35, 80, 30
        ],
        GruntsReserve =
        [
            0, 17, 22, 34, 20, 32, 0, 0, 35, 60, 25, 35, 0, 0, 35, 27, 25, 0, 35, 0,
            35, 70, 0, 25, 35, 0, 35, 0, 0, 25, 35, 0, 0, 35, 75, 25, 35, 0, 0, 35,
            30, 27, 35, 0, 35, 80, 30
        ],
        Electrodes =
        [
            5, 15, 25, 25, 20, 25, 0, 0, 25, 0, 20, 25, 0, 0, 25, 5, 20, 0, 25, 0,
            25, 0, 0, 20, 25, 0, 25, 0, 0, 20, 25, 0, 0, 25, 0, 20, 25, 0, 0, 25,
            0, 15, 25, 0, 25, 0, 15
        ],
        Mommies =
        [
            1, 1, 2, 2, 15, 3, 4, 3, 3, 3, 0, 3, 3, 3, 3, 5, 0, 3, 3, 3,
            3, 3, 3, 8, 3, 3, 3, 3, 3, 25, 3, 3, 3, 3, 3, 0, 3, 3, 3, 3,
            3, 0, 3, 3, 3, 3, 10
        ],
        Daddies =
        [
            1, 1, 2, 2, 0, 3, 4, 3, 3, 3, 22, 3, 3, 3, 3, 5, 0, 3, 3, 3,
            3, 3, 3, 8, 3, 3, 3, 3, 3, 0, 3, 3, 3, 3, 3, 25, 3, 3, 3, 3,
            3, 0, 3, 3, 3, 3, 10
        ],
        Mikeys =
        [
            0, 1, 2, 2, 1, 3, 4, 3, 3, 3, 0, 3, 3, 3, 3, 5, 22, 3, 3, 3,
            3, 3, 3, 8, 3, 3, 3, 3, 3, 1, 3, 3, 3, 3, 3, 0, 3, 3, 3, 3,
            3, 25, 3, 3, 3, 3, 10
        ],
        Hulks =
        [
            0, 5, 6, 7, 0, 7, 12, 0, 8, 4, 0, 8, 0, 13, 8, 20, 2, 0, 3, 14,
            8, 3, 0, 2, 8, 15, 8, 0, 13, 1, 8, 16, 0, 8, 4, 1, 8, 0, 16, 8,
            25, 2, 8, 16, 8, 6, 2
        ],
        Brains =
        [
            0, 0, 0, 0, 15, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0, 20, 0, 0, 0,
            0, 0, 0, 20, 0, 0, 0, 0, 0, 21, 0, 0, 0, 0, 0, 22, 0, 0, 0, 0,
            0, 23, 0, 0, 0, 0, 25
        ],
        Spheroids =
        [
            0, 1, 3, 4, 1, 4, 0, 0, 5, 5, 1, 5, 0, 0, 5, 2, 1, 0, 5, 0,
            5, 5, 0, 2, 5, 0, 5, 0, 6, 1, 5, 0, 0, 5, 5, 1, 5, 0, 0, 5,
            2, 1, 5, 0, 5, 5, 1
        ],
        SpheroidsReserve =
        [
            0, 1, 3, 4, 1, 4, 0, 0, 5, 5, 1, 5, 0, 0, 5, 2, 1, 0, 5, 0,
            5, 5, 0, 2, 5, 0, 5, 0, 6, 1, 5, 0, 0, 5, 5, 1, 5, 0, 0, 5,
            2, 1, 5, 0, 5, 5, 1
        ],
        Quarks =
        [
            0, 0, 0, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 12, 0, 0, 0, 0, 0, 12,
            0, 0, 0, 0, 0, 12, 0, 0, 7, 0, 0, 12, 0, 1, 1, 1, 1, 0, 13, 1,
            2, 2, 2, 14, 2, 1, 1
        ],
        QuarksReserve =
        [
            0, 0, 0, 0, 0, 0, 10, 0, 0, 0, 0, 0, 0, 12, 0, 0, 0, 0, 0, 12,
            0, 0, 0, 0, 0, 12, 0, 0, 7, 0, 0, 12, 0, 1, 1, 1, 1, 0, 13, 1,
            2, 2, 2, 14, 2, 1, 1
        ],
        BerzerkRobots =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0
        ],
        BerzerkRobotsReserve =
        [
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0
        ],
        Openings =
        [
            0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
            2, 2, 2, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
            4, 4, 4, 4, 4, 4, 4
        ],
        BerzerkSpeak =
        [
            true, true, true, true, false, true, false, false, true, true,
            false, true, false, false, true, true, false, false, true, false,
            true, true, false, false, true, false, true, false, false, false,
            true, false, false, false, false, false, false, false, false, false,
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
            true, true, true, true, true, true, true, true, true, true,
            true, true, true, true, true, true, true, true, true, true,
            true, true, true, true, true, true, true, true, true, true,
            true, true, true, true, true, true, true, true, true, true,
            true, true, true, true, true, true, true
        ],
        TerminatorWaves =
        [
            false, false, false, false, false, false, false, true, false, false,
            false, false, true, false, false, false, false, true, false, false,
            false, false, true, false, false, false, false, true, false, false,
            false, false, true, false, false, false, false, true, false, false,
            false, false, false, false, false, false, false
        ],
        XmasTreeElectrodes =
        [
            true, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false, false, false, false,
            false, false, false, false, false, false, false
        ],
        MaxDropsX2 =
        [
            10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 10, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11, 11,
            11, 11, 11, 11, 11, 11, 11
        ],
        GruntMoveDelay =
        [
            20, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 14, 14, 14, 14, 14, 14, 14, 13, 13,
            13, 13, 13, 13, 14, 14, 14, 14, 14, 14, 14, 13, 13, 13, 13, 13, 13, 13, 13, 12,
            12, 12, 12, 12, 12, 15, 3
        ],
        GruntSpeedFloor =
        [
            9, 7, 6, 5, 5, 5, 5, 5, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
            4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 3, 3, 3, 4, 3, 3, 3, 3, 3,
            3, 3, 3, 3, 3, 4, 3
        ],
        EnforcerFireDelay =
        [
            30, 28, 26, 24, 22, 20, 18, 18, 18, 16, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 14, 14, 14
        ],
        SpheroidDropDelay =
        [
            30, 28, 26, 24, 30, 20, 18, 18, 16, 18, 25, 12, 12, 12, 12, 25, 25, 25, 12, 12,
            12, 18, 18, 20, 14, 14, 14, 14, 14, 14, 25, 14, 14, 14, 18, 25, 12, 12, 12, 12,
            12, 25, 12, 12, 12, 18, 20
        ],
        HulkBeatIntervalArcadeFrames =
        [
            8, 8, 7, 7, 7, 7, 7, 7, 6, 6, 6, 6, 6, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 5, 5, 5, 5, 5
        ],
        BrainFireDelay =
        [
            64, 64, 64, 64, 64, 40, 40, 40, 38, 38, 38, 38, 38, 38, 38, 38, 38, 38, 38, 36,
            36, 36, 36, 36, 32, 32, 32, 32, 32, 32, 32, 32, 32, 30, 30, 30, 30, 30, 30, 25,
            25, 25, 25, 25, 25, 25, 25
        ],
        BrainBeatWaitArcadeFrames =
        [
            8, 8, 8, 8, 8, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 6, 6,
            6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 6,
            6, 6, 6, 6, 6, 6, 6
        ],
        TankFireDelay =
        [
            32, 32, 32, 32, 32, 32, 32, 32, 30, 30, 30, 30, 30, 30, 30, 28, 28, 28, 28, 28,
            28, 28, 28, 28, 30, 30, 30, 30, 30, 30, 30, 28, 28, 28, 28, 28, 28, 28, 26, 26,
            26, 26, 26, 24, 24, 24, 24
        ],
        ShellSpeed =
        [
            176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176, 176,
            176, 176, 176, 176, 184, 184, 184, 184, 184, 184, 184, 184, 184, 184, 184, 184, 192, 192, 192, 192,
            192, 192, 192, 192, 192, 192, 192
        ],
        QuarkDropDelay =
        [
            16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15, 15, 15, 15,
            15, 15, 15, 15, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14,
            14, 14, 14, 14, 14, 14, 14
        ],
        QuarkMaxSpeed =
        [
            50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 50, 56, 56, 56, 56, 56, 56,
            56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 56, 60, 60, 60, 60, 60, 60,
            60, 60, 60, 60, 60, 60, 60
        ]
    };
}
