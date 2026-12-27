using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>Each game style and game mode has its own wave table, which can be changed without the others (notes §157).</summary>
public sealed class WaveTablesTests
{
    [Fact]
    public void AnAlternateGame_ReadsTheOnePlayerTable()
    {
        Assert.Same(WaveTables.GetExtended(GameMode.OnePlayer), WaveTables.GetExtended(GameMode.TwoPlayerAlternate));
    }

    [Fact]
    public void Get_RejectsAGameStyleThatIsNotOne()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => WaveTables.Get((GameStyle)99, GameMode.OnePlayer));

        Assert.Equal("gameStyle", exception.ParamName);
    }

    [Fact]
    public void Get_RejectsATwoPlayerSimultaneousClassicGame()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous));
    }

    [Fact]
    public void TheTwoExtendedTables_AreNotTheSame_SoEachCanBeChangedOnItsOwn()
    {
        Assert.NotSame(WaveTables.GetExtended(GameMode.OnePlayer), WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous));
    }

    [Fact]
    public void GetExtended_RejectsAGameModeThatIsNotOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WaveTables.GetExtended((GameMode)99));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(22, 2)]
    [InlineData(23, 4)]
    [InlineData(47, 4)]
    [InlineData(48, 4)]
    public void TheTwoPlayerSimultaneousTable_OpensMoreDoorsOnLaterWaves(int waveNumber, int expectedOpenings)
    {
        Assert.Equal(expectedOpenings, WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous).GetParameters(waveNumber).Openings);
    }

    [Fact]
    public void TheExtendedOnePlayerTable_StartsWithNoOpenings()
    {
        Assert.All(WaveTables.GetExtended(GameMode.OnePlayer).Waves, waveTableRow => Assert.Equal(0, waveTableRow.Openings));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(25)]
    public void TheTwoPlayerSimultaneousTable_StartsHoldingBackAsManyAgainOfEachRobot_FromWave2(int waveNumber)
    {
        var row = WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous).GetParameters(waveNumber);
        var expected = row;
        if (waveNumber == 1)
            expected = row with { GruntCount = 0, SpheroidCount = 0, QuarkCount = 0, BerzerkRobotCount = 0 };

        Assert.Equal(
            [expected.GruntCount, expected.SpheroidCount, expected.QuarkCount, expected.BerzerkRobotCount],
            [row.GruntReserveCount, row.SpheroidReserveCount, row.QuarkReserveCount, row.BerzerkRobotReserveCount]);
    }
}
