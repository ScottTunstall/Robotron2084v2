using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Events;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Electrodes;

/// <summary>
///     Each shape of electrode is its own size, as in the arcade (disassembly <c>$3B05</c> onwards). The "2084" electrode
///     of every tenth wave is 18 by 7 arcade pixels, not the usual 10 by 9.
/// </summary>
public sealed class ElectrodeSizeTests
{
    [Theory]
    [InlineData(1, 10, 9)]
    [InlineData(5, 6, 9)] // the thin one
    [InlineData(8, 10, 10)]
    [InlineData(9, 10, 9)]
    [InlineData(10, 18, 7)] // "2084"
    [InlineData(20, 18, 7)]
    public void AnElectrodesBox_IsTheSizeOfItsWavesShape(int wave, int arcadeWidth, int arcadeHeight)
    {
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100), wave);

        var bounds = electrode.GetBounds();

        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(arcadeWidth), bounds.Width);
        Assert.Equal(ScreenSize.ToPortPixelsFromArcadePixels(arcadeHeight), bounds.Height);
    }

    [Fact]
    public void ThereIsASizeForEveryShape()
    {
        Assert.Equal(
            WavePaletteTables.ElectrodeVariantByWaveMod10.Max() + 1,
            CollisionSizes.ElectrodeCollisionSizeByVariant.Count);
    }

    [Fact]
    public void TheWide2084Electrodes_AreAllPutInsideTheWall()
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(10, ElectrodeCount: 60))
            .Build();
        var bounds = playField.GetPlayfieldBounds();

        Assert.All(playField.PlayfieldEntities.Electrodes, electrode =>
        {
            var electrodeBounds = electrode.GetBounds();
            Assert.True(electrodeBounds.X >= bounds.X && electrodeBounds.Right <= bounds.Right, $"electrode at x {electrodeBounds.X} to {electrodeBounds.Right}");
            Assert.True(electrodeBounds.Y >= bounds.Y && electrodeBounds.Bottom <= bounds.Bottom, $"electrode at y {electrodeBounds.Y} to {electrodeBounds.Bottom}");
        });
    }
}
