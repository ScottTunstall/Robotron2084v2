using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>A bonus wave has one grunt and a big family, which is bigger at a harder difficulty setting (port only).</summary>
public sealed class BonusWaveTableTests
{
    [Fact]
    public void ThereIsARowForEachDifficultySetting()
    {
        Assert.Equal(GameSettings.MaxDifficulty - GameSettings.MinimumDifficulty + 1, BonusWaveTable.Rows.Count);
    }

    [Fact]
    public void ABonusWave_HasOneGrunt_AndNothingElseButTheFamily()
    {
        var waveParams = BonusWaveTable.GetWaveParams(7, GameSettings.RecommendedDifficulty);

        Assert.Equal(
            new WaveParams(7, GruntCount: 1, MommyCount: 10, DaddyCount: 10, MikeyCount: 10, GruntMoveDelay: 15, GruntSpeedFloor: 4,
                IsBonusWave: true, SayBonusWave: true),
            waveParams);
    }

    [Fact]
    public void EveryRow_HasPreciselyOneGrunt()
    {
        Assert.All(BonusWaveTable.Rows, row => Assert.Equal(1, row.GruntCount));
    }

    [Fact]
    public void TheHarderTheSetting_TheMoreFamilyMembers_UpToAFullFamilyList()
    {
        var familyCounts = BonusWaveTable.Rows.Select(row => row.MommyCount + row.DaddyCount + row.MikeyCount).ToList();

        Assert.Equal(familyCounts.Distinct().Order(), familyCounts);
        Assert.Equal(FamilyList.SlotCount, familyCounts[^1]);
    }

    [Fact]
    public void OnlyTheExtendedTables_HaveBonusWaves()
    {
        Assert.Null(WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).WholeFamilyRescuesForBonusWave);
        Assert.Null(WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous).WholeFamilyRescuesForBonusWave);
        Assert.Equal(3, WaveTables.Get(GameStyle.Extended, GameMode.OnePlayer).WholeFamilyRescuesForBonusWave);
        Assert.Equal(3, WaveTables.Get(GameStyle.Extended, GameMode.TwoPlayerSimultaneous).WholeFamilyRescuesForBonusWave);
    }
}
