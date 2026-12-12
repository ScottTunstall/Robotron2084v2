using Robotron2084.Level;
using Robotron2084.Level.Waves;
using Xunit;

namespace Robotron2084.Tests.Level;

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
        Assert.Equal(expected, WaveTable.ResolveWave(wave));
    }
}
