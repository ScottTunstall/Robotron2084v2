using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>Each game style and game mode has its own wave table, which can be changed without the others (notes §157).</summary>
public sealed class WaveTablesTests
{
    private static readonly WaveTable[] EveryTable =
    [
        WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer), WaveTables.Get(GameStyle.Extended, GameMode.OnePlayer), WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous),
        WaveTables.Get(GameStyle.Extended, GameMode.TwoPlayerSimultaneous)
    ];

    [Theory]
    [InlineData(GameStyle.Classic)]
    [InlineData(GameStyle.Extended)]
    public void AnAlternateGame_ReadsTheOnePlayerTableOfItsStyle(GameStyle gameStyle)
    {
        Assert.Same(WaveTables.Get(gameStyle, GameMode.OnePlayer), WaveTables.Get(gameStyle, GameMode.TwoPlayerAlternate));
    }

    [Fact]
    public void Get_RejectsAGameStyleThatIsNotOne()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => WaveTables.Get((GameStyle)99, GameMode.OnePlayer));

        Assert.Equal("gameStyle", exception.ParamName);
    }

    [Fact]
    public void NoTwoTablesAreTheSame_SoEachCanBeChangedOnItsOwn()
    {
        Assert.Equal(EveryTable.Length, EveryTable.Distinct(ReferenceEqualityComparer.Instance).Count());
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(19, 2)]
    [InlineData(20, 4)]
    [InlineData(39, 4)]
    [InlineData(40, 4)]
    [InlineData(41, 4)]
    public void TheTwoPlayerSimultaneousClassicTable_OpensMoreDoorsOnLaterWaves(int waveNumber, int expectedOpenings)
    {
        Assert.Equal(expectedOpenings, WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous).GetParameters(waveNumber).Openings);
    }

    [Fact]
    public void TheOnePlayerTables_StartWithNoOpenings()
    {
        Assert.All(WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves, waveTableRow => Assert.Equal(0, waveTableRow.Openings));
        Assert.All(WaveTables.Get(GameStyle.Extended, GameMode.OnePlayer).Waves, waveTableRow => Assert.Equal(0, waveTableRow.Openings));
    }

    [Fact]
    public void TheClassicOnePlayerTable_HoldsNoRobotsBack()
    {
        Assert.All(WaveTables.Get(GameStyle.Classic, GameMode.OnePlayer).Waves, waveTableRow => Assert.Equal([0, 0, 0, 0],
        [
            waveTableRow.GruntReserveCount, waveTableRow.SpheroidReserveCount, waveTableRow.QuarkReserveCount, waveTableRow.BerzerkRobotReserveCount
        ]));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(25)]
    public void TheTwoPlayerSimultaneousTables_StartHoldingBackAsManyAgainOfEachRobot_FromWave2(int waveNumber)
    {
        Assert.All([WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous), WaveTables.Get(GameStyle.Extended, GameMode.TwoPlayerSimultaneous)], table =>
        {
            var row = table.GetParameters(waveNumber);
            var expected = row;
            if (waveNumber == 1)
                expected = row with { GruntCount = 0, SpheroidCount = 0, QuarkCount = 0, BerzerkRobotCount = 0 };

            Assert.Equal(
                [expected.GruntCount, expected.SpheroidCount, expected.QuarkCount, expected.BerzerkRobotCount],
                [row.GruntReserveCount, row.SpheroidReserveCount, row.QuarkReserveCount, row.BerzerkRobotReserveCount]);
        });
    }
}
