using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>Which waves are Terminator waves, and that every other wave is still there (port only; notes §175).</summary>
public sealed class TerminatorWaveTableTests
{
    private static readonly int[] TerminatorWaves = [8, 13, 18, 23, 28, 33, 38];

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void TheExtendedTerminatorWaves_AreEveryFifthWaveFrom8(GameMode gameMode)
    {
        Assert.Equal(TerminatorWaves, GetWaves(GameStyle.Extended, gameMode).Where(wave => wave.TerminatorWave).Select(wave => wave.ResolvedWave));
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void NoClassicWaveIsATerminatorWave(GameMode gameMode)
    {
        Assert.DoesNotContain(GetWaves(GameStyle.Classic, gameMode), wave => wave.TerminatorWave);
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void ATerminatorWaveHasAFamily_AndNoOtherRobotsOrElectrodes(GameMode gameMode)
    {
        Assert.All(GetWaves(GameStyle.Extended, gameMode).Where(wave => wave.TerminatorWave), wave =>
        {
            Assert.Equal(0, wave.GruntCount + wave.HulkCount + wave.BrainCount + wave.SpheroidCount + wave.QuarkCount + wave.BerzerkRobotCount +
                            wave.ElectrodeCount);
            Assert.Equal(0, wave.GruntReserveCount + wave.SpheroidReserveCount + wave.QuarkReserveCount + wave.BerzerkRobotReserveCount);
            Assert.Equal([3, 3, 3], [wave.MommyCount, wave.DaddyCount, wave.MikeyCount]);
        });
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void TheOtherWaves_AreEveryArcadeWave_InOrder_WithItsRobotsFamilyAndSpeeds(GameMode gameMode)
    {
        var others = GetWaves(GameStyle.Extended, gameMode).Where(wave => !wave.TerminatorWave).Select(GetArcadeValues);

        Assert.Equal(GetWaves(GameStyle.Classic, gameMode).Select(GetArcadeValues), others);
    }

    [Theory]
    [InlineData(48, 25)]
    [InlineData(51, 28)]
    [InlineData(70, 47)]
    [InlineData(71, 25)]
    public void AfterTheLastWave_TheSameArcadeWavesRepeatAsInTheArcade_WithTheTerminatorWavesAmongThem(int waveNumber, int expectedWave)
    {
        Assert.Equal(expectedWave, ExtendedWaveTable.Table.ResolveWave(waveNumber));
        Assert.Equal(expectedWave, TwoPlayerSimultaneousExtendedWaveTable.Table.ResolveWave(waveNumber));
        Assert.Equal(GetArcadeValues(ClassicWaveTable.Table.GetParameters(41)), GetArcadeValues(ExtendedWaveTable.Table.GetParameters(48)));
    }

    /// <summary>Takes away what the arcade's table does not have: the wave's own number and the port's own switches.</summary>
    private static WaveTableRow GetArcadeValues(WaveTableRow wave)
    {
        return wave with { ResolvedWave = 0, BerzerkSpeak = false, GorfSpeak = false, EvilOttos = false, XmasTreeElectrodes = false };
    }

    private static WaveTableRow[] GetWaves(GameStyle gameStyle, GameMode gameMode)
    {
        var table = WaveTables.Get(gameStyle, gameMode);
        return [.. Enumerable.Range(1, table.WaveCount).Select(table.GetParameters)];
    }
}
