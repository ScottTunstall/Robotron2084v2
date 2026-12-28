using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Palette;
using Robotron2084.Tuning;

namespace Robotron2084.States.Menus;

/// <summary>The "ROBOTRON: 2084" logo at the top of the menu page, which moves and changes colour as the title page's does.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             The large title letters, "ROBOTRON:", form up one after another. The "2084" goes up below them, in colours of its
///             own, once the last letter has settled.
///         </item>
///         <item>
///             The letters go through the title page's seven colours, with its white flash, from the moment the page opens
///             (<see cref="PresentationPagePalette" />). They are kept in a palette of the logo's own, so nothing else on the
///             screen changes colour with them, and there is nothing to put back when the page is left.
///         </item>
///         <item>Port only: the arcade has no menu page.</item>
///     </list>
/// </remarks>
internal sealed class MainMenuLogo
{
    /// <summary>The top of the large title letters, in arcade pixels from the top of the page.</summary>
    private const int LargeTitleLettersRow = 14;

    /// <summary>The top of the "2084" mark, in arcade pixels from the top of the page.</summary>
    private const int Logo2084Row = LargeTitleLettersRow + 33;

    /// <summary>The logo's own palette, which only the large title letters are drawn from.</summary>
    private readonly GamePalette _logoPalette = new();

    private readonly PresentationPagePalette _presentationPagePalette = new();

    /// <summary>The large title letters forming up, or null until the logo is first drawn.</summary>
    private LargeTitleLetterAppear? _largeTitleLetterAppear;

    /// <summary>Makes the logo, with no letters up yet.</summary>
    public MainMenuLogo()
    {
        _presentationPagePalette.Start(_logoPalette);
    }

    /// <summary>Draws the letters that have started to form up, and the "2084" once they have all settled.</summary>
    /// <param name="spriteBatch">What the logo is drawn with.</param>
    /// <param name="textureSet">The logo's sprites.</param>
    /// <remarks>
    ///     The letters' appear is made on the first draw, not when the page opens, because it reads the letters from the
    ///     mask's pixels, and a test opens the page with no textures.
    /// </remarks>
    public void Draw(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        _largeTitleLetterAppear ??= LargeTitleLetterAppear.CreateFromMasks(textureSet.LargeTitleLettersRimTexture,
            textureSet.LargeTitleLettersCoreTexture,
            GetCentredBounds(textureSet.LargeTitleLettersRimTexture, LargeTitleLettersRow).Location);
        _largeTitleLetterAppear.Draw(spriteBatch, textureSet.BlitterDraw, GetRimColour(), GetCoreColour());
        if (!_largeTitleLetterAppear.IsFinished())
            return;

        textureSet.BlitterDraw.DrawSprite(spriteBatch, textureSet.Title2084Texture,
            GetCentredBounds(textureSet.Title2084Texture, Logo2084Row), Color.White);
    }

    /// <summary>Moves the letters and their colours on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Update()
    {
        _presentationPagePalette.Update(_logoPalette);
        _largeTitleLetterAppear?.Update();
    }

    /// <summary>Gets the colour of the letters' body now.</summary>
    internal Color GetCoreColour()
    {
        return _logoPalette.GetColour(_presentationPagePalette.GetLargeTitleLettersPaletteIndex());
    }

    /// <summary>Gets the colour of the letters' rim now.</summary>
    internal Color GetRimColour()
    {
        return _logoPalette.GetColour(_presentationPagePalette.GetLargeTitleLettersRimPaletteIndex());
    }

    /// <summary>Gets where a sprite goes so that it is in the middle of the screen, at the port's sprite scale.</summary>
    /// <param name="texture">The sprite, in arcade pixels.</param>
    /// <param name="y">The top of the sprite, in arcade pixels from the top of the page.</param>
    private static Rectangle GetCentredBounds(Texture2D texture, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(texture.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(texture.Height);
        return new Rectangle((ScreenSize.Width - width) / 2, PageLayout.ToPortY(y), width, height);
    }
}
