using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Electrodes;

/// <summary>The Christmas present electrode, and the mix of trees and presents, are the port's own, not the arcade's (notes §168).</summary>
public sealed class XmasPresentElectrodeTests
{
    private static readonly IntVector2 Spot = new(100, 100);

    [Fact]
    public void AWaveWithTreesAndPresents_HasSomeOfEach_AndNoOtherElectrodes()
    {
        var electrodes = BuildPlayField(5, hasPresents: true).PlayfieldEntities.Electrodes.ToList();

        Assert.Equal(25, electrodes.Count);
        Assert.Contains(electrodes, electrode => electrode is XmasTreeElectrode);
        Assert.Contains(electrodes, electrode => electrode is XmasPresentElectrode);
        Assert.All(electrodes, electrode => Assert.IsAssignableFrom<XmasElectrode>(electrode));
    }

    [Fact]
    public void AWaveWithTreesOnly_HasNoPresents()
    {
        Assert.All(BuildPlayField(1, hasPresents: false).PlayfieldEntities.Electrodes, electrode => Assert.IsType<XmasTreeElectrode>(electrode));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)] // the arcade's electrode is 6 by 9 on this wave
    public void ATreeAndAPresentAreTheSizeOfTheirSprites_OnEveryWave(int wave)
    {
        XmasElectrode[] electrodes =
        [
            new XmasTreeElectrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, Spot, wave),
            new XmasPresentElectrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, Spot, wave)
        ];

        Rectangle expected = new(Spot.X, Spot.Y, ScreenSize.ToPortPixelsFromArcadePixels(10), ScreenSize.ToPortPixelsFromArcadePixels(9));
        Assert.All(electrodes, electrode => Assert.Equal(expected, electrode.GetBounds()));
    }

    [Fact]
    public void AKilledPresent_ShowsItsOwnSmallerFrames_ThenIsGone()
    {
        TextureSet textureSet = new(new DistinctTextureSource());
        XmasPresentElectrode present = new(textureSet, NullGameEvents.Instance, Spot, 1);
        var playField = new PlayFieldBuilder().Build();
        List<object> shown = [present.GetCurrentAnimationFrameTexture()];

        present.Kill();
        for (var tick = 0; tick < 60 && !present.IsDead(); tick++)
        {
            shown.Add(present.GetCurrentAnimationFrameTexture());
            present.Update(new GameTime(), playField);
        }

        Assert.True(present.IsDead());
        Assert.Equal(textureSet.XmasPresentElectrodeAnimationFrameTextures, shown.Distinct());
    }

    private static PlayField BuildPlayField(int wave, bool hasPresents)
    {
        var waveParams = new WaveParams(wave, ElectrodeCount: 25, EnableXmasTreeElectrodes: true, EnableXmasPresentElectrodes: hasPresents);
        return new PlayFieldBuilder().WithParameters(waveParams).Build();
    }
}
