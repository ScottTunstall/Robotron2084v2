using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

public sealed class WaveTableTests
{
    [Fact]
    public void ForWave_KnownArcadeValues()
    {
        var w9 = ClassicWaveTable.Table.GetParameters(9);
        Assert.Equal(60, w9.GruntCount);
        Assert.Equal(0, w9.ElectrodeCount);
        Assert.Equal(5, w9.SpheroidCount);

        var w40 = ClassicWaveTable.Table.GetParameters(40);
        Assert.Equal(30, w40.GruntCount);
        Assert.Equal(25, w40.BrainCount);
        Assert.Equal(10, w40.MommyCount);
        Assert.Equal(1, w40.SpheroidCount);
        Assert.Equal(1, w40.QuarkCount);
    }

    [Fact]
    public void ForWave_Wave41_EqualsWave21_WholeRow()
    {
        Assert.Equal(ClassicWaveTable.Table.GetParameters(21), ClassicWaveTable.Table.GetParameters(41));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(40, 40)]
    [InlineData(41, 21)]
    [InlineData(42, 22)]
    [InlineData(60, 40)]
    [InlineData(61, 21)]
    [InlineData(100, 40)]
    [InlineData(0, 1)]
    public void ResolveWave_AppliesArcadeRepeatRule(int wave, int expected)
    {
        Assert.Equal(expected, ClassicWaveTable.Table.ResolveWave(wave));
    }

    [Theory]
    [InlineData(40, 0)]
    [InlineData(40, -1)]
    [InlineData(40, 41)]
    [InlineData(0, 20)]
    public void ResolveWave_RejectsARepeatCountTheTableCannotHave(int waveCount, int repeatedCount)
    {
        var classic = ClassicWaveTable.Table;
        var table = new WaveTable
        {
            WaveCount = waveCount,
            RepeatedCount = repeatedCount,
            Grunts = classic.Grunts,
            Electrodes = classic.Electrodes,
            Mommies = classic.Mommies,
            Daddies = classic.Daddies,
            Mikeys = classic.Mikeys,
            Hulks = classic.Hulks,
            Brains = classic.Brains,
            Spheroids = classic.Spheroids,
            Quarks = classic.Quarks,
            BerzerkRobots = classic.BerzerkRobots,
            GruntsReserve = classic.GruntsReserve,
            SpheroidsReserve = classic.SpheroidsReserve,
            QuarksReserve = classic.QuarksReserve,
            BerzerkRobotsReserve = classic.BerzerkRobotsReserve,
            Openings = classic.Openings,
            BerzerkSpeak = classic.BerzerkSpeak,
            GorfSpeak = classic.GorfSpeak,
            EvilOttos = classic.EvilOttos,
            XmasTreeElectrodes = classic.XmasTreeElectrodes,
            MaxDropsX2 = classic.MaxDropsX2,
            GruntMoveDelay = classic.GruntMoveDelay,
            GruntSpeedFloor = classic.GruntSpeedFloor,
            EnforcerFireDelay = classic.EnforcerFireDelay,
            SpheroidDropDelay = classic.SpheroidDropDelay,
            HulkBeatIntervalArcadeFrames = classic.HulkBeatIntervalArcadeFrames,
            BrainFireDelay = classic.BrainFireDelay,
            BrainBeatWaitArcadeFrames = classic.BrainBeatWaitArcadeFrames,
            TankFireDelay = classic.TankFireDelay,
            ShellSpeed = classic.ShellSpeed,
            QuarkDropDelay = classic.QuarkDropDelay,
            QuarkMaxSpeed = classic.QuarkMaxSpeed
        };

        Assert.Throws<InvalidOperationException>(() => table.ResolveWave(41));
    }
}
