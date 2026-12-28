using Microsoft.Xna.Framework;
using Robotron2084.States;
using Robotron2084.States.Menus;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>
///     How long the menu page waits when nobody touches it (port only). The title page it then goes to needs real sprites, which a
///     test has not got, so only the wait is tested.
/// </summary>
public sealed class MainMenuStateIdleTests
{
    /// <summary>One second less than the 2 minutes the page waits.</summary>
    private const int SecondsJustBeforeLeaving = 119;

    [Fact]
    public void LeftAlone_ThePageIsStillUpJustBeforeTwoMinutes()
    {
        var mainMenuState = new MainMenuState(TestGameStateParams.Create());
        var gameStateManager = new GameStateManager(mainMenuState);
        var oneSecond = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1));

        for (var second = 0; second < SecondsJustBeforeLeaving; second++)
            gameStateManager.Update(oneSecond);

        Assert.Same(mainMenuState, gameStateManager.CurrentGameState);
    }
}
