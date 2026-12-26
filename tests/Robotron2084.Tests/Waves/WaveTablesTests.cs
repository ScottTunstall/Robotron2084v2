using Robotron2084.Session.Models;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>Each game style and game mode has its own wave table, which can be changed without the others (notes §157).</summary>
public sealed class WaveTablesTests
{
    private static readonly WaveTable[] EveryTable =
    [
        ClassicWaveTable.Table, ExtendedWaveTable.Table, TwoPlayerSimultaneousClassicWaveTable.Table,
        TwoPlayerSimultaneousExtendedWaveTable.Table
    ];

    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate)]
    public void AOnePlayerOrAlternateGame_ReadsItsStylesOwnTable(GameStyle gameStyle, GameMode gameMode)
    {
        var expected = ExtendedWaveTable.Table;
        if (gameStyle == GameStyle.Classic)
            expected = ClassicWaveTable.Table;

        Assert.Same(expected, WaveTables.Get(gameStyle, gameMode));
    }

    [Fact]
    public void ATwoPlayerSimultaneousGame_ReadsItsOwnTableForEachStyle()
    {
        Assert.Same(TwoPlayerSimultaneousClassicWaveTable.Table, WaveTables.Get(GameStyle.Classic, GameMode.TwoPlayerSimultaneous));
        Assert.Same(TwoPlayerSimultaneousExtendedWaveTable.Table, WaveTables.Get(GameStyle.Extended, GameMode.TwoPlayerSimultaneous));
    }

    [Fact]
    public void Get_RejectsAGameStyleThatIsNotOne()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => WaveTables.Get((GameStyle)99, GameMode.OnePlayer));

        Assert.Equal("gameStyle", exception.ParamName);
    }

    [Fact]
    public void EveryTable_HasAValueForEveryWaveInEveryColumn()
    {
        Assert.All(EveryTable, table => Assert.True(table.IsComplete()));
    }

    [Fact]
    public void NoTwoTablesShareAColumn_SoEachCanBeChangedOnItsOwn()
    {
        Assert.Equal(EveryTable.Length, EveryTable.Select(table => table.Grunts).Distinct(ReferenceEqualityComparer.Instance).Count());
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
        Assert.Equal(expectedOpenings, TwoPlayerSimultaneousClassicWaveTable.Table.GetParameters(waveNumber).Openings);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(22, 2)]
    [InlineData(24, 4)]
    [InlineData(47, 4)]
    [InlineData(48, 4)]
    public void TheTwoPlayerSimultaneousExtendedTable_OpensMoreDoorsOnLaterWaves(int waveNumber, int expectedOpenings)
    {
        Assert.Equal(expectedOpenings, TwoPlayerSimultaneousExtendedWaveTable.Table.GetParameters(waveNumber).Openings);
    }

    [Fact]
    public void TheOnePlayerTables_StartWithNoOpenings()
    {
        Assert.All(ClassicWaveTable.Table.Openings, openings => Assert.Equal(0, openings));
        Assert.All(ExtendedWaveTable.Table.Openings, openings => Assert.Equal(0, openings));
    }

    [Fact]
    public void TheClassicOnePlayerTable_HoldsNoRobotsBack()
    {
        var table = ClassicWaveTable.Table;

        IReadOnlyList<int>[] reserves = [table.GruntsReserve, table.SpheroidsReserve, table.QuarksReserve, table.BerzerkRobotsReserve];

        Assert.All(reserves, column => Assert.All(column, count => Assert.Equal(0, count)));
    }

    [Fact]
    public void EveryWaveThatHoldsRobotsBack_OpensDoorsToLetThemIn()
    {
        Assert.All(EveryTable, table =>
        {
            for (var waveNumber = 1; waveNumber <= table.WaveCount; waveNumber++)
            {
                var row = table.GetParameters(waveNumber);
                var held = row.GruntReserveCount + row.SpheroidReserveCount + row.QuarkReserveCount +
                           row.BerzerkRobotReserveCount;
                Assert.True(held == 0 || row.Openings > 0, $"wave {waveNumber} holds {held} back with no openings");
            }
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(25)]
    public void TheTwoPlayerSimultaneousTables_StartHoldingBackAsManyAgainOfEachRobot_FromWave2(int waveNumber)
    {
        Assert.All([TwoPlayerSimultaneousClassicWaveTable.Table, TwoPlayerSimultaneousExtendedWaveTable.Table], table =>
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

    [Fact]
    public void ATableWithAShortColumn_IsRefused()
    {
        var table = new WaveTable
        {
            Grunts = [1], Electrodes = [], Mommies = [], Daddies = [], Mikeys = [], Hulks = [], Brains = [], Spheroids = [],
            Quarks = [], BerzerkRobots = [], GruntsReserve = [], SpheroidsReserve = [], QuarksReserve = [],
            BerzerkRobotsReserve = [], Openings = [], BerzerkSpeak = [], GorfSpeak = [], EvilOttos = [], TerminatorWaves = [], XmasTreeElectrodes = [], MaxDropsX2 = [], GruntMoveDelay = [], GruntSpeedFloor = [],
            EnforcerFireDelay = [], SpheroidDropDelay = [], HulkBeatIntervalArcadeFrames = [], BrainFireDelay = [],
            BrainBeatWaitArcadeFrames = [], TankFireDelay = [], ShellSpeed = [], QuarkDropDelay = [], QuarkMaxSpeed = []
        };

        Assert.False(table.IsComplete());
        Assert.Throws<InvalidOperationException>(() => table.GetParameters(1));
    }
}
