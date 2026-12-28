using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Palette;
using Robotron2084.States.Menus;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>The menu page's logo changes colour as the title page's does. Port only.</summary>
public sealed class MainMenuLogoTests
{
    /// <summary>The palette's code for the white flash.</summary>
    private const byte WhiteFlashColour = 0xFF;

    /// <summary>Long enough for the letters to go through all seven colours: 28 fiftieths of a second for each.</summary>
    private const int WholeCycleArcadeFrames = 7 * 28;

    [Fact]
    public void TheLetters_GoThroughAllTheTitlePagesColours_WithItsWhiteFlash()
    {
        var mainMenuLogo = new MainMenuLogo();
        var coreColours = new HashSet<Color>();
        var rimColours = new HashSet<Color>();
        for (var tick = 0; tick < ArcadeClock.ToPortTicksRoundedUp(WholeCycleArcadeFrames); tick++)
        {
            coreColours.Add(mainMenuLogo.GetCoreColour());
            rimColours.Add(mainMenuLogo.GetRimColour());
            mainMenuLogo.Update();
        }

        var expectedColours = PresentationPagePalette.PageColours.Append(WhiteFlashColour).Select(RobotronColour.CreateFromByte).ToHashSet();
        Assert.Equal(expectedColours, coreColours);
        Assert.Equal(expectedColours, rimColours);
    }
}
