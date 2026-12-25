using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Graphics;

namespace Robotron2084.Tests;

/// <summary>Gives a different texture object for each sprite, so that a test can tell them apart. They cannot be drawn.</summary>
internal sealed class DistinctTextureSource : ITextureSource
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
