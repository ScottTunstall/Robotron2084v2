using Robotron2084.States.Attract;

namespace Robotron2084.States;

/// <summary>Works out where the player goes when they ask to go back from the screen that is showing. Port only.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>From a menu or settings page, or a screen opened from one: the page before it.</item>
///         <item>From a page with none before it: the title page.</item>
///         <item>From the attract sequence: out of the program.</item>
///         <item>
///             From a page that is waiting for an input, or from a game: nowhere. Those screens decide for themselves
///             what to do.
///         </item>
///     </list>
/// </remarks>
internal static class BackNavigation
{
    /// <summary>Goes back from the screen that is showing.</summary>
    /// <param name="gameStateManager">The screens.</param>
    /// <param name="createTitlePage">Makes the title page.</param>
    /// <param name="exitProgram">Ends the program.</param>
    public static void GoBack(GameStateManager gameStateManager, Func<IGameState> createTitlePage, Action exitProgram)
    {
        var menuPage = gameStateManager.CurrentGameState as IMenuPage;
        if (menuPage is not null && menuPage.IsWaitingForInput())
            return;

        if (gameStateManager.HasPreviousPage())
        {
            gameStateManager.GoBackToPreviousPage();
            return;
        }

        if (menuPage is not null)
        {
            gameStateManager.TransitionTo(createTitlePage());
            return;
        }

        if (AttractNavigation.GetStep(gameStateManager.CurrentGameState) is not null)
            exitProgram();
    }
}
