using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>A CLASSIC wave can have any of the arcade's electrodes and no other. As the game comes, each has the arcade's own.</summary>
public sealed class ClassicElectrodeTypeTests
{
    /// <summary>The names are in the order of the arcade's shapes. Disassembly: $3B05 to $3B85.</summary>
    [Fact]
    public void TheTypes_AreTheArcadesNineShapes()
    {
        Assert.Equal(["Star", "Snowflake", "Square", "Triangle", "Rectangle", "Diamond", "TwentyEightyFour", "HollowSquare", "Spiral"], Enum.GetNames<ClassicElectrodeType>());
        Assert.Equal(Enumerable.Range(0, CollisionSizes.ElectrodeCollisionSizeByVariant.Count), Enum.GetValues<ClassicElectrodeType>().Select(type => (int)type));
    }

    /// <summary>The arcade goes through its shapes every ten waves. RRG23.ASM GTWCOL; disassembly ELECTRODE_ANIMATION_FRAME_METADATA_OFFSET_TABLE.</summary>
    [Fact]
    public void EveryWave_HasTheShapeTheArcadeHas_EvenAfterTheTableRepeats()
    {
        var waveSource = new ClassicWaveSource(ClassicWaveTableDefaults.Table);

        Assert.All(Enumerable.Range(1, 120), waveNumber =>
            Assert.Equal(WavePaletteTables.GetElectrodeVariant(waveNumber), waveSource.GetWaveParams(waveNumber).ElectrodeVariant));
    }
}
