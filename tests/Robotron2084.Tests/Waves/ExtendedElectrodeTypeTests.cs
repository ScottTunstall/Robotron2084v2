using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>An EXTENDED wave can have any of the arcade's electrodes, or one of the port's own (port only, notes §181).</summary>
public sealed class ExtendedElectrodeTypeTests
{
    private static readonly ExtendedWaveTableRow Wave = ExtendedWaveTableDefaults.Table.Waves[0];

    [Theory]
    [InlineData(ExtendedElectrodeType.Star, 0)]
    [InlineData(ExtendedElectrodeType.Snowflake, 1)]
    [InlineData(ExtendedElectrodeType.Square, 2)]
    [InlineData(ExtendedElectrodeType.Triangle, 3)]
    [InlineData(ExtendedElectrodeType.Rectangle, 4)]
    [InlineData(ExtendedElectrodeType.Diamond, 5)]
    [InlineData(ExtendedElectrodeType.TwentyEightyFour, 6)]
    [InlineData(ExtendedElectrodeType.HollowSquare, 7)]
    [InlineData(ExtendedElectrodeType.Spiral, 8)]
    public void AnArcadeType_IsOneOfTheArcadesShapes(ExtendedElectrodeType electrodeType, int variant)
    {
        var waveParams = WaveParams.CreateFromWave(1, Wave with { ElectrodeType = electrodeType });

        Assert.Equal(variant, waveParams.ElectrodeVariant);
        Assert.Null(waveParams.IndestructibleElectrodeType);
    }

    [Fact]
    public void ABlock_IsNotOneOfTheArcadesShapes()
    {
        var waveParams = WaveParams.CreateFromWave(1, Wave with { ElectrodeType = ExtendedElectrodeType.Block });

        Assert.Null(waveParams.ElectrodeVariant);
        Assert.Equal(ExtendedElectrodeType.Block, waveParams.IndestructibleElectrodeType);
    }
}
