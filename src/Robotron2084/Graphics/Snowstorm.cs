using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>Snow that drifts down the whole screen, turning as it falls. Port only (notes §169).</summary>
/// <remarks>
///     <list type="bullet">
///         <item>The far flakes are falling already when it starts. The near ones drift in from the top.</item>
///         <item>The number of flakes never changes: each one that leaves at the bottom comes back at the top.</item>
///         <item>It is drawn in two parts: the far flakes before the logos, and the near ones after them. Text is drawn after both.</item>
///     </list>
/// </remarks>
public sealed class Snowstorm
{
    /// <summary>The biggest flake that is drawn with the small sprite, in arcade pixels.</summary>
    /// <remarks>
    ///     The smallest flake above it is drawn at half a port pixel for each pixel of the big sprite. Any smaller and the
    ///     smoothing would miss some of that sprite's pixels.
    /// </remarks>
    private const int MaxSmallSpriteSizeArcadePixels = 3;

    /// <summary>The shades of white of the flakes behind the logos, brightest first. Each size of flake is shared out evenly between them.</summary>
    internal static readonly IReadOnlyList<Color> BackgroundShades =
    [
        Color.White,
        new(205, 205, 205),
        new(160, 160, 160)
    ];

    /// <summary>The sizes of flake, smallest first. The bigger ones look nearer, so there are fewer of them, they fall faster and they are in front of the logos.</summary>
    internal static readonly IReadOnlyList<SnowflakeSizeRow> SizeRows =
    [
        new(2, 63, 35, 55, IsBehindLogos: true),
        new(3, 45, 50, 75, IsBehindLogos: true),
        new(4, 17, 70, 95, IsBehindLogos: true),
        new(5, 15, 85, 115, IsBehindLogos: true),
        new(6, 20, 100, 150, IsBehindLogos: false),
        new(7, 17, 140, 195, IsBehindLogos: false)
    ];

    private readonly Texture2D _smallSnowflakeTexture;
    private readonly List<Snowflake> _snowflakes = [];
    private readonly Texture2D _snowflakeTexture;

    /// <summary>Makes a snowstorm that is just starting.</summary>
    /// <param name="snowflakeTexture">The flake's sprite.</param>
    /// <param name="smallSnowflakeTexture">The sprite of the flakes that are too small to show the detail of the other.</param>
    /// <param name="random">Where the snowstorm's random numbers come from.</param>
    /// <exception cref="ArgumentNullException">Any of them is null.</exception>
    public Snowstorm(Texture2D snowflakeTexture, Texture2D smallSnowflakeTexture, Random random)
    {
        ArgumentNullException.ThrowIfNull(snowflakeTexture);
        ArgumentNullException.ThrowIfNull(smallSnowflakeTexture);
        ArgumentNullException.ThrowIfNull(random);

        _snowflakeTexture = snowflakeTexture;
        _smallSnowflakeTexture = smallSnowflakeTexture;
        foreach (var snowflakeSizeRow in SizeRows)
            for (var i = 0; i < snowflakeSizeRow.FlakeCount; i++)
                _snowflakes.Add(new Snowflake(snowflakeSizeRow, GetShade(snowflakeSizeRow, i), random));
    }

    /// <summary>Moves every flake on by one port tick.</summary>
    public void Update()
    {
        foreach (var snowflake in _snowflakes)
            snowflake.Update();
    }

    /// <summary>Draws the flakes that fall behind the logos. Call it before anything on the page is drawn.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that draws sprites.</param>
    public void DrawBehindLogos(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
    {
        DrawFlakes(spriteBatch, blitterDraw, isBehindLogos: true);
    }

    /// <summary>Draws the flakes that fall in front of the logos. Call it after the logos are drawn, and before the text.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that draws sprites.</param>
    public void DrawInFrontOfLogos(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
    {
        DrawFlakes(spriteBatch, blitterDraw, isBehindLogos: false);
    }

    /// <summary>Draws the flakes of one part of the snow, the smallest first, so that the ones that look nearest are on top.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="blitterDraw">The blitter that draws sprites.</param>
    /// <param name="isBehindLogos">True for the flakes behind the logos, false for the ones in front.</param>
    private void DrawFlakes(SpriteBatch spriteBatch, BlitterDraw blitterDraw, bool isBehindLogos)
    {
        foreach (var snowflake in _snowflakes)
        {
            if (snowflake.IsBehindLogos != isBehindLogos)
                continue;

            var centre = new Point(ToPortPixels(snowflake.X), ToPortPixels(snowflake.Y));
            var size = ScreenSize.ToPortPixelsFromArcadePixels(snowflake.SizeArcadePixels);
            var turnRadians = snowflake.Turn * MathHelper.TwoPi / Snowflake.FullTurn;
            blitterDraw.DrawSpriteTurned(spriteBatch, GetTexture(snowflake), centre, size, turnRadians, snowflake.Shade);
        }
    }

    /// <summary>Gets the sprite that suits a flake's size.</summary>
    /// <param name="snowflake">The flake.</param>
    private Texture2D GetTexture(Snowflake snowflake)
    {
        if (snowflake.SizeArcadePixels <= MaxSmallSpriteSizeArcadePixels)
            return _smallSnowflakeTexture;

        return _snowflakeTexture;
    }

    /// <summary>Gets a flake's shade of white. The flakes in front of the logos are all the brightest one, because they look nearest.</summary>
    /// <param name="snowflakeSizeRow">The flake's size.</param>
    /// <param name="flakeNumber">Which flake of that size it is, counted from 0.</param>
    private static Color GetShade(SnowflakeSizeRow snowflakeSizeRow, int flakeNumber)
    {
        if (snowflakeSizeRow.IsBehindLogos)
            return BackgroundShades[flakeNumber % BackgroundShades.Count];

        return Color.White;
    }

    /// <summary>Changes a place in 256ths of an arcade pixel into whole port pixels.</summary>
    /// <param name="subpixels">The place, in 256ths of an arcade pixel.</param>
    private static int ToPortPixels(int subpixels)
    {
        return ScreenSize.ToPortPixelsFromArcadePixels(subpixels) >> ScreenSize.SubpixelBits;
    }
}
