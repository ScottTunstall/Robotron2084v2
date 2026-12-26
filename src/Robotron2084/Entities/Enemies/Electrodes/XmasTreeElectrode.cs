using Robotron2084.Core.Models;
using Robotron2084.Events;
using Robotron2084.Graphics;

namespace Robotron2084.Entities.Enemies.Electrodes;

/// <summary>An electrode that looks like a Christmas tree. Port only (notes §168).</summary>
public sealed class XmasTreeElectrode : XmasElectrode
{
    /// <summary>Makes a Christmas tree for the given wave.</summary>
    /// <param name="textureSet">The shared texture set.</param>
    /// <param name="gameEvents">Where the electrode announces what happens to it.</param>
    /// <param name="position">Where the electrode's top-left corner is.</param>
    /// <param name="wave">The wave number.</param>
    public XmasTreeElectrode(TextureSet textureSet, IGameEvents gameEvents, IntVector2 position, int wave)
        : base(textureSet, gameEvents, position, wave, textureSet.XmasTreeElectrodeAnimationFrameTextures)
    {
    }
}
