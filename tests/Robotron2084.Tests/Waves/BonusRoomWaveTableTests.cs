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
        var waves = GetWaves(gameMode);

        Assert.Equal(BonusRooms, waves.Where(wave => wave.IsSpecialWave).Select(wave => wave.WaveNumber));
        Assert.Equal(BonusRooms, waves.Where(wave => wave.IsBonusWave).Select(wave => wave.WaveNumber));
        Assert.All(BonusRooms, waveNumber =>
        {
            var waveBefore = waves[waveNumber - 2];
            Assert.True(waveBefore.QuarkCount >= 10, $"wave {waveBefore.WaveNumber}");
            Assert.Equal(0, waveBefore.GruntCount);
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
            Assert.Equal(0, wave.GruntCount + wave.HulkCount + wave.BrainCount + wave.SpheroidCount + wave.QuarkCount + wave.BerzerkRobotCount);
            Assert.Equal(0, wave.GruntReserveCount + wave.SpheroidReserveCount + wave.QuarkReserveCount + wave.BerzerkRobotReserveCount);
            Assert.False(wave.BerzerkSpeak);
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
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void NoWaveHasMoreFamilyThanThePlayfieldHasPlacesFor(GameMode gameMode)
    {
        Assert.All(GetWaves(gameMode), wave => Assert.InRange(CountFamily(wave), 0, FamilyList.SlotCount));
    }

    [Theory]
    [InlineData(GameMode.OnePlayer)]
    [InlineData(GameMode.TwoPlayerAlternate)]
    [InlineData(GameMode.TwoPlayerSimultaneous)]
    public void TheOtherWaves_AreEveryArcadeWave_InOrder(GameMode gameMode)
    {
        var others = GetWaves(gameMode).Where(wave => !wave.IsSpecialWave).Select(GetArcadeValues);

        Assert.Equal(ArcadeWaveValues.GetTableRows(), others);
    }

    [Theory]
    [InlineData(47, 47)]
    [InlineData(48, 24)]
    [InlineData(50, 26)]
    [InlineData(71, 47)]
    [InlineData(72, 24)]
    public void AfterTheLastWave_TheSameArcadeWavesRepeatAsInTheArcade_WithTheirBonusRooms(int waveNumber, int expectedWave)
    {
        Assert.Equal(expectedWave, WaveTables.GetExtended(GameMode.OnePlayer).ResolveWave(waveNumber));
        Assert.Equal(expectedWave, WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous).ResolveWave(waveNumber));
        Assert.Equal(ArcadeWaveValues.GetTableRows()[20], GetArcadeValues(WaveTables.GetExtended(GameMode.OnePlayer).GetParameters(48)));
    }

    private static int CountFamily(ExtendedWaveTableRow wave)
    {
        return wave.MommyCount + wave.DaddyCount + wave.MikeyCount;
    }

    /// <summary>Gets the values the arcade has too, in the order of <see cref="ArcadeWaveValues.GetTableRows" />.</summary>
    private static int[] GetArcadeValues(ExtendedWaveTableRow wave)
    {
        return
        [
            wave.GruntCount, wave.ElectrodeCount, wave.MommyCount, wave.DaddyCount, wave.MikeyCount, wave.HulkCount, wave.BrainCount, wave.SpheroidCount, wave.QuarkCount,
            wave.MaxEnforcersPerSpheroid, wave.GruntMoveDelay, wave.ShortestGruntMoveDelay, wave.EnforcerFireDelay, wave.SpheroidDropDelay, wave.HulkMoveDelay,
            wave.BrainFireDelay, wave.BrainMoveDelay, wave.TankFireDelay, wave.TankShellSpeed, wave.QuarkDropDelay, wave.QuarkMaxSpeed
        ];
    }

    private static ExtendedWaveTableRow[] GetBonusRooms(GameMode gameMode)
    {
        return [.. GetWaves(gameMode).Where(wave => wave.IsSpecialWave)];
    }

    private static ExtendedWaveTableRow[] GetWaves(GameMode gameMode)
    {
        return [.. WaveTables.GetExtended(gameMode).Waves];
    }
}
