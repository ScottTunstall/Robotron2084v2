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
        var w9 = WaveTables.GetClassic().GetParameters(9);
        Assert.Equal(60, w9.GruntCount);
        Assert.Equal(0, w9.ElectrodeCount);
        Assert.Equal(5, w9.SpheroidCount);

        var w40 = WaveTables.GetClassic().GetParameters(40);
        Assert.Equal(30, w40.GruntCount);
        Assert.Equal(25, w40.BrainCount);
        Assert.Equal(10, w40.MommyCount);
        Assert.Equal(1, w40.SpheroidCount);
        Assert.Equal(1, w40.QuarkCount);
    }

    [Fact]
    public void ForWave_Wave41_EqualsWave21_WholeRow()
    {
        Assert.Equal(WaveTables.GetClassic().GetParameters(21), WaveTables.GetClassic().GetParameters(41));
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
        Assert.Equal(expected, WaveTables.GetClassic().ResolveWave(wave));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(41)]
    public void ARepeatCountTheTableCannotHave_IsRefused(int repeatedCount)
    {
        var waves = WaveTables.GetClassic().Waves;

        var exception = Assert.Throws<ArgumentException>(() => new ClassicWaves(waves, repeatedCount));

        Assert.Contains($"RepeatedCount is {repeatedCount}", exception.Message);
    }

    [Fact]
    public void ATableWithNoWaves_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => new ClassicWaves([], 1));
        Assert.Throws<ArgumentException>(() => new ClassicWaves(default, 1));
        Assert.Throws<ArgumentException>(() => new ExtendedWaves([], 1));
    }

    [Fact]
    public void WavesOutOfOrder_AreRefused()
    {
        var firstWave = GetFirstWave();

        var exception = Assert.Throws<ArgumentException>(() => new ClassicWaves([firstWave, firstWave], 1));

        Assert.Contains("Wave 2: WaveNumber is 1", exception.Message);
        var extendedWave = WaveTables.GetExtended(GameMode.OnePlayer).Waves[0];
        Assert.Contains("Wave 2: WaveNumber is 1", Assert.Throws<ArgumentException>(() => new ExtendedWaves([extendedWave, extendedWave], 1)).Message);
    }

    [Fact]
    public void EveryProblemInEveryWave_IsInTheMessage()
    {
        var firstWave = GetFirstWave() with { GruntCount = -1, QuarkMaxSpeed = 0 };
        var secondWave = GetFirstWave() with { WaveNumber = 2, HulkCount = -3 };

        var exception = Assert.Throws<ArgumentException>(() => new ClassicWaves([firstWave, secondWave], 1));

        Assert.Contains("Wave 1: GruntCount is -1", exception.Message);
        Assert.Contains("Wave 1: QuarkMaxSpeed is 0", exception.Message);
        Assert.Contains("Wave 2: HulkCount is -3", exception.Message);
    }

    [Fact]
    public void MoreWavesThanTheWaveNumberCanCount_AreRefused()
    {
        var firstWave = GetFirstWave();
        ImmutableArray<ClassicWaveTableRow> waves = [.. Enumerable.Range(1, ClassicWaveLimits.MostWaves + 1).Select(waveNumber => firstWave with { WaveNumber = waveNumber })];

        Assert.Single(ClassicWaves.GetProblems(waves, 1));
        Assert.Empty(ClassicWaves.GetProblems(waves[..^1], 1));
    }

    private static ClassicWaveTableRow GetFirstWave()
    {
        return WaveTables.GetClassic().Waves[0];
    }
}
