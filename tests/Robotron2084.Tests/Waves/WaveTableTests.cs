using System.Collections.Immutable;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

public sealed class WaveTableTests
{
    [Fact]
    public void ForWave_KnownArcadeValues()
    {
        var w9 = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).GetParameters(9);
        Assert.Equal(60, w9.GruntCount);
        Assert.Equal(0, w9.ElectrodeCount);
        Assert.Equal(5, w9.SpheroidCount);

        var w40 = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).GetParameters(40);
        Assert.Equal(30, w40.GruntCount);
        Assert.Equal(25, w40.BrainCount);
        Assert.Equal(10, w40.MommyCount);
        Assert.Equal(1, w40.SpheroidCount);
        Assert.Equal(1, w40.QuarkCount);
    }

    [Fact]
    public void ForWave_Wave41_EqualsWave21_WholeRow()
    {
        Assert.Equal(WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).GetParameters(21), WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).GetParameters(41));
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
        Assert.Equal(expected, WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).ResolveWave(wave));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(41)]
    public void ARepeatCountTheTableCannotHave_IsRefused(int repeatedCount)
    {
        var waves = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves;

        var exception = Assert.Throws<ArgumentException>(() => new WaveTable(waves, repeatedCount));

        Assert.Contains($"RepeatedCount is {repeatedCount}", exception.Message);
    }

    [Fact]
    public void ABonusWaveForNoRescues_IsRefused()
    {
        var waves = WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves;

        Assert.Throws<ArgumentException>(() => new WaveTable(waves, 1, 0));
    }

    [Fact]
    public void ATableWithNoWaves_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => new WaveTable([], 1));
    }

    [Fact]
    public void WavesOutOfOrder_AreRefused()
    {
        var firstWave = GetFirstWave();

        var exception = Assert.Throws<ArgumentException>(() => new WaveTable([firstWave, firstWave], 1));

        Assert.Contains("Wave 2: WaveNumber is 1", exception.Message);
    }

    [Fact]
    public void EveryProblemInEveryWave_IsInTheMessage()
    {
        var firstWave = GetFirstWave() with { GruntCount = -1, QuarkMaxSpeed = 0 };
        var secondWave = GetFirstWave() with { WaveNumber = 2, HulkCount = -3 };

        var exception = Assert.Throws<ArgumentException>(() => new WaveTable([firstWave, secondWave], 1));

        Assert.Contains("Wave 1: GruntCount is -1", exception.Message);
        Assert.Contains("Wave 1: QuarkMaxSpeed is 0", exception.Message);
        Assert.Contains("Wave 2: HulkCount is -3", exception.Message);
    }

    [Fact]
    public void MoreWavesThanTheWaveNumberCanCount_AreRefused()
    {
        var firstWave = GetFirstWave();
        ImmutableArray<WaveTableRow> waves = [.. Enumerable.Range(1, WaveLimits.MostWaves + 1).Select(waveNumber => firstWave with { WaveNumber = waveNumber })];

        Assert.Single(WaveTable.GetProblems(waves, 1, null));
        Assert.Empty(WaveTable.GetProblems(waves[..^1], 1, null));
    }

    private static WaveTableRow GetFirstWave()
    {
        return WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves[0];
    }
}
