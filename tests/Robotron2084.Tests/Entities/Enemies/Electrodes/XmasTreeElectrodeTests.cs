using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Events;
using Robotron2084.Graphics;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Electrodes;

/// <summary>The Christmas tree electrode is the port's own, not the arcade's (notes §168).</summary>
public sealed class XmasTreeElectrodeTests
{
    private static readonly IntVector2 Spot = new(100, 100);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AWaveWithChristmasTrees_HasNoOtherElectrodes_AndAnyOtherWaveHasNone(bool hasTrees)
    {
        var playField = new PlayFieldBuilder()
            .WithParameters(new WaveParams(1, ElectrodeCount: 5, EnableXmasTreeElectrodes: hasTrees))
            .Build();

        Assert.Equal(5, playField.PlayfieldEntities.Electrodes.Count());
        Assert.All(playField.PlayfieldEntities.Electrodes, electrode => Assert.Equal(hasTrees, electrode is XmasTreeElectrode));
    }

    [Fact]
    public void ItIsTheSameSizeAsTheOrdinaryElectrodeOfItsWave()
    {
        var ordinary = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, Spot);
        var tree = new XmasTreeElectrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, Spot, 1);

        Assert.Equal(ordinary.GetBounds(), tree.GetBounds());
    }

    [Fact]
    public void ItShowsTheWholeTree_ThenItsOwnSmallerOnes_ForAsLongAsTheOrdinaryElectrodeDoes()
    {
        TextureSet textureSet = new(new DistinctTextureSource());
        XmasTreeElectrode tree = new(textureSet, NullGameEvents.Instance, Spot, 1);
        Electrode ordinary = new(textureSet, NullGameEvents.Instance, Spot);
        Assert.Same(textureSet.XmasTreeElectrodeAnimationFrameTextures[0], tree.GetCurrentAnimationFrameTexture());

        var treeFrames = GetFramesShownWhileDying(tree);
        var ordinaryFrames = GetFramesShownWhileDying(ordinary);

        Assert.Equal(textureSet.XmasTreeElectrodeAnimationFrameTextures, treeFrames.Distinct());
        Assert.Equal(
            ordinaryFrames.Select(frame => Array.IndexOf(textureSet.ElectrodeAnimationFrameTextures, frame)),
            treeFrames.Select(frame => Array.IndexOf(textureSet.XmasTreeElectrodeAnimationFrameTextures, frame)));
    }

    /// <summary>Kills an electrode and gives the animation frame it shows on each tick until it is gone.</summary>
    private static List<Texture2D> GetFramesShownWhileDying(Electrode electrode)
    {
        var playField = new PlayFieldBuilder().Build();
        List<Texture2D> shown = [];
        electrode.Kill();
        for (var tick = 0; tick < 60 && !electrode.IsDead(); tick++)
        {
            shown.Add(electrode.GetCurrentAnimationFrameTexture());
            electrode.Update(new GameTime(), playField);
        }

        return shown;
    }

    /// <summary>Gives a different texture object for each sprite, so that a test can tell them apart. They cannot be drawn.</summary>
    private sealed class DistinctTextureSource : ITextureSource
    {
        /// <inheritdoc />
        public Texture2D Create(int width, int height, Color[] pixels)
        {
            return CreateTexture();
        }

        /// <inheritdoc />
        public Texture2D CreateSolid(int width, int height, Color colour)
        {
            return CreateTexture();
        }

        /// <inheritdoc />
        public Texture2D Load(string assetName)
        {
            return CreateTexture();
        }

        /// <inheritdoc />
        public Texture2D[] LoadAll(string[] assetNames)
        {
            return [.. assetNames.Select(_ => CreateTexture())];
        }

        /// <summary>Makes a texture object with no graphics device behind it.</summary>
        private static Texture2D CreateTexture()
        {
            var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
            GC.SuppressFinalize(texture);
            return texture;
        }
    }
}
