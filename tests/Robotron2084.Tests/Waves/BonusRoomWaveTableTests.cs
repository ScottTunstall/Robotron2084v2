using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>Which EXTENDED waves are bonus rooms and what is in them, and that every arcade wave is still there (port only; notes §177).</summary>
public sealed class BonusRoomWaveTableTests
{
    private static readonly int[] BonusRooms = [8, 14, 20, 26, 32, 38, 44];

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void ABonusRoomFollowsEveryTankWave(GameMode gameMode)
    {
        var waves = GetWaves(GameStyle.Extended, gameMode);

        Assert.Equal(BonusRooms, waves.Where(wave => wave.IsSpecialWave).Select(wave => wave.WaveNumber));
        Assert.Equal(BonusRooms, waves.Where(wave => wave.SayBonusWave).Select(wave => wave.WaveNumber));
        Assert.All(BonusRooms, waveNumber =>
        {
            var waveBefore = waves[waveNumber - 2];
            Assert.True(waveBefore.QuarkCount >= 10, $"wave {waveBefore.WaveNumber}");
            Assert.Equal(0, waveBefore.GruntCount);
        });
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void NoClassicWaveIsSpecial_OrHasATimeLimit_OrHasAnythingButTheArcadesElectrodes(GameMode gameMode)
    {
        Assert.All(GetWaves(GameStyle.Classic, gameMode), wave =>
        {
            Assert.False(wave.IsSpecialWave);
            Assert.False(wave.SayBonusWave);
            Assert.Equal(0, wave.TimeLimitInSeconds);
            Assert.Equal(ElectrodeType.Ordinary, wave.ElectrodeType);
        });
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void ABonusRoomLastsThirtySeconds_WithIndestructibleElectrodes_AndNoRobotsOrSpeech(GameMode gameMode)
    {
        Assert.All(GetBonusRooms(gameMode), wave =>
        {
            Assert.Equal(30, wave.TimeLimitInSeconds);
            Assert.True(wave.ElectrodeCount > 0);
            Assert.NotNull(IndestructibleElectrodeTypes.Find(wave.ElectrodeType));
            Assert.False(wave.XmasTreeElectrodes || wave.XmasPresentElectrodes);
            Assert.Equal(0, wave.GruntCount + wave.HulkCount + wave.BrainCount + wave.SpheroidCount + wave.QuarkCount + wave.BerzerkRobotCount);
            Assert.Equal(0, wave.GruntReserveCount + wave.SpheroidReserveCount + wave.QuarkReserveCount + wave.BerzerkRobotReserveCount);
            Assert.False(wave.BerzerkSpeak || wave.GorfSpeak || wave.EvilOttos);
        });
    }

    [Fact]
    public void APlayerOnTheirOwn_HasHalfTheFamilyThatTwoPlayersTogetherHave()
    {
        var family = GetBonusRooms(GameMode.OnePlayer).Select(CountFamily);
        var familyForTwo = GetBonusRooms(GameMode.TwoPlayerSimultaneous).Select(CountFamily);

        Assert.Equal(familyForTwo, family.Select(count => count * 2));
    }

    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerSimultaneous)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous)]
    public void NoWaveHasMoreFamilyThanThePlayfieldHasPlacesFor(GameStyle gameStyle, GameMode gameMode)
    {
        Assert.All(GetWaves(gameStyle, gameMode), wave => Assert.InRange(CountFamily(wave), 0, FamilyList.SlotCount));
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void TheOtherWaves_AreEveryArcadeWave_InOrder(GameMode gameMode)
    {
        var others = GetWaves(GameStyle.Extended, gameMode).Where(wave => !wave.IsSpecialWave).Select(GetArcadeValues);

        Assert.Equal(GetWaves(GameStyle.Classic, gameMode).Select(GetArcadeValues), others);
    }

    [Theory]
    [InlineData(47, 47)]
    [InlineData(48, 24)]
    [InlineData(50, 26)]
    [InlineData(71, 47)]
    [InlineData(72, 24)]
    public void AfterTheLastWave_TheSameArcadeWavesRepeatAsInTheArcade_WithTheirBonusRooms(int waveNumber, int expectedWave)
    {
        Assert.Equal(expectedWave, WaveTables.Get(GameStyle.Extended, GameMode.OnePlayer).ResolveWave(waveNumber));
        Assert.Equal(expectedWave, WaveTables.Get(GameStyle.Extended, GameMode.TwoPlayerSimultaneous).ResolveWave(waveNumber));
        Assert.Equal(GetArcadeValues(WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).GetParameters(41)), GetArcadeValues(WaveTables.Get(GameStyle.Extended, GameMode.OnePlayer).GetParameters(48)));
    }

    private static int CountFamily(WaveTableRow wave)
    {
        return wave.MommyCount + wave.DaddyCount + wave.MikeyCount;
    }

    /// <summary>Takes away what the arcade's table does not have: the wave's own number and the port's own switches.</summary>
    private static WaveTableRow GetArcadeValues(WaveTableRow wave)
    {
        return wave with { WaveNumber = 0, BerzerkSpeak = false, GorfSpeak = false, EvilOttos = false, XmasTreeElectrodes = false, XmasPresentElectrodes = false };
    }

    private static WaveTableRow[] GetBonusRooms(GameMode gameMode)
    {
        return [.. GetWaves(GameStyle.Extended, gameMode).Where(wave => wave.IsSpecialWave)];
    }

    private static WaveTableRow[] GetWaves(GameStyle gameStyle, GameMode gameMode)
    {
        return [.. WaveTables.Get(gameStyle, gameMode).Waves];
    }
}
