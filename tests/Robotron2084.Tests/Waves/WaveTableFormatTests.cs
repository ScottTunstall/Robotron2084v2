using System.Text.Json.Nodes;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>What a CLASSIC table has is fixed. A test here that fails means that CLASSIC was changed: undo the change, and leave the test as it is.</summary>
public sealed class WaveTableFormatTests
{
    private static readonly string[] ClassicTableNames = ["RepeatedCount", "Waves"];

    private static readonly string[] ClassicWaveNames =
    [
        "WaveNumber",
        "GruntCount",
        "ElectrodeCount",
        "MommyCount",
        "DaddyCount",
        "MikeyCount",
        "HulkCount",
        "BrainCount",
        "SpheroidCount",
        "QuarkCount",
        "BerzerkRobotCount",
        "GruntReserveCount",
        "SpheroidReserveCount",
        "QuarkReserveCount",
        "BerzerkRobotReserveCount",
        "Openings",
        "BerzerkSpeak",
        "GorfSpeak",
        "EvilOttos",
        "MaxDropsX2",
        "GruntMoveDelay",
        "GruntSpeedFloor",
        "EnforcerFireDelay",
        "SpheroidDropDelay",
        "HulkBeatIntervalArcadeFrames",
        "BrainFireDelay",
        "BrainBeatWaitArcadeFrames",
        "TankFireDelay",
        "ShellSpeed",
        "QuarkDropDelay",
        "QuarkMaxSpeed",
        "ElectrodeType",
        "TimeLimitInSeconds"
    ];

    [Fact]
    public void AClassicTable_HasNothingNew()
    {
        Assert.Equal(ClassicTableNames.Order(), GetNames(typeof(WaveTable), WaveTableFormat.Classic).Order());
        Assert.Equal(ClassicWaveNames, GetNames(typeof(WaveTableRow), WaveTableFormat.Classic));
    }

    [Fact]
    public void TheClassicFile_HasNothingNew()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Content", "Waves", WaveTableFileNames.Classic);
        var table = JsonNode.Parse(File.ReadAllText(path))!.AsObject();

        Assert.Equal(ClassicTableNames, table.Select(value => value.Key));
        Assert.All(table["Waves"]!.AsArray(), wave => Assert.Equal(ClassicWaveNames, wave!.AsObject().Select(value => value.Key)));
    }

    [Theory]
    [InlineData(WaveTableFileNames.Extended)]
    [InlineData(WaveTableFileNames.TwoPlayerSimultaneousExtended)]
    public void AnExtendedTable_HasEverything(string fileName)
    {
        var waveTableFormat = WaveTableFormat.Get(fileName);

        Assert.All(typeof(WaveTable).GetProperties(), property => Assert.True(waveTableFormat.Has(property.Name)));
        Assert.All(typeof(WaveTableRow).GetProperties(), property => Assert.True(waveTableFormat.Has(property.Name)));
    }

    private static string[] GetNames(Type type, WaveTableFormat waveTableFormat)
    {
        return [.. type.GetProperties().Select(property => property.Name).Where(waveTableFormat.Has)];
    }
}
