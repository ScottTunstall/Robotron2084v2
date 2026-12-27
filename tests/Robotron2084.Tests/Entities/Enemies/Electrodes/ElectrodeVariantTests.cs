using Robotron2084.Core;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Electrodes;

/// <summary>A wave's electrodes are the shape the wave says, at the size of that shape.</summary>
public sealed class ElectrodeVariantTests
{
    [Theory]
    [InlineData(0, 10, 9)]
    [InlineData(4, 6, 9)]
    [InlineData(6, 18, 7)] // "2084"
    [InlineData(8, 10, 10)]
    public void AWave_HasTheShapeItSays_AtTheSizeOfThatShape(int variant, int arcadeWidth, int arcadeHeight)
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(3, ElectrodeCount: 10, ElectrodeVariant: variant)).Build();

        Assert.Equal(10, playField.PlayfieldEntities.Electrodes.Count);
        Assert.All(playField.PlayfieldEntities.Electrodes, electrode =>
        {
            Assert.Equal(variant, electrode.GetVariantIndex());
            Assert.Equal(WavePaletteTables.GetElectrodePaletteIndex(3), electrode.GetTintPaletteIndex());
            Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(arcadeWidth), electrode.GetBounds().Width);
            Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(arcadeHeight), electrode.GetBounds().Height);
        });
    }
}
