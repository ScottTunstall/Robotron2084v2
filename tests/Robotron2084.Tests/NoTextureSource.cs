using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics;

namespace Robotron2084.Tests;

/// <summary>
///     The sprites a headless test builds its entities with. A test process has no graphics device, so nothing
///     can be loaded: every handle comes back null, but an animation still comes back with the RIGHT NUMBER of
///     frames, because the entities index into those animations. Enough to construct and run an entity, never enough to
///     draw one — nothing in the suite draws, and no test asks an entity for its frame.
/// </summary>
internal sealed class NoTextureSource : ITextureSource
{
    /// <inheritdoc />
    public Texture2D Create(int width, int height, Color[] pixels)
    {
        return null!;
    }

    /// <inheritdoc />
    public Texture2D CreateSolid(int width, int height, Color colour)
    {
        return null!;
    }

    /// <inheritdoc />
    public Texture2D Load(string assetName)
    {
        return null!;
    }

    /// <inheritdoc />
    public Texture2D[] LoadAll(string[] assetNames)
    {
        return new Texture2D[assetNames.Length];
    }
}
