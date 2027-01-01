using Robotron2084.States.Attract;
using Robotron2084.States.Models;

namespace Robotron2084.States;

/// <summary>The pages the player came through to get to the screen that is showing, so they can go back one at a time.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no menus.</item>
///         <item>
///             A page is on the trail once at most. Going to a page that is already on it cuts the trail back to that
///             page, so
///             going back never goes round in circles.
///         </item>
///         <item>The trail ends when a game starts, or when a page is left for the attract sequence.</item>
///     </list>
/// </remarks>
internal sealed class PageTrail
{
    /// <summary>The pages, the one the player came to first at the start. The screen that is showing is not one of them.</summary>
    private readonly List<IMenuPage> _menuPages = [];

    /// <summary>Gets the page the player was on before the screen that is showing.</summary>
    /// <exception cref="InvalidOperationException">There is none. Ask <see cref="HasPreviousPage" /> first.</exception>
    public IMenuPage GetPreviousPage()
    {
        if (!HasPreviousPage())
            throw new InvalidOperationException("There is no page to go back to.");

        return _menuPages[^1];
    }

    /// <summary>Says whether there is a page to go back to.</summary>
    public bool HasPreviousPage()
    {
        return _menuPages.Count > 0;
    }

    /// <summary>Puts a page on the trail, as the player opens a screen from it.</summary>
    /// <param name="menuPage">The page they are leaving.</param>
    /// <param name="nextGameState">The screen they are opening.</param>
    public void RecordOpening(IMenuPage menuPage, IGameState nextGameState)
    {
        _menuPages.Add(menuPage);
        if (nextGameState is IMenuPage nextMenuPage)
            CutBackTo(nextMenuPage.GetKind());
    }

    /// <summary>
    ///     Keeps the trail right as one screen takes over from another. Going from page to page adds to it, and going on
    ///     through the attract sequence leaves it alone.
    /// </summary>
    /// <param name="gameState">The screen that is being left.</param>
    /// <param name="nextGameState">The screen that is taking over.</param>
    public void RecordMove(IGameState gameState, IGameState nextGameState)
    {
        if (nextGameState is IMenuPage nextMenuPage)
        {
            RecordMoveToPage(gameState, nextMenuPage);
            return;
        }

        if (!IsAttractScreen(gameState) || !IsAttractScreen(nextGameState))
            _menuPages.Clear();
    }

    /// <summary>Takes the previous page off the trail, as the player goes back to it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is none. Ask <see cref="HasPreviousPage" /> first.</exception>
    public void RemovePreviousPage()
    {
        _menuPages.RemoveAt(_menuPages.Count - 1);
    }

    /// <summary>Says whether a screen is part of the attract sequence, or is shown before it and goes on to it.</summary>
    private static bool IsAttractScreen(IGameState gameState)
    {
        return gameState is IBeforeAttractState || AttractNavigation.GetStep(gameState) is not null;
    }

    /// <summary>Takes a page off the trail, and every page after it. A page that is not on the trail changes nothing.</summary>
    private void CutBackTo(MenuPageKind menuPageKind)
    {
        var index = GetIndex(menuPageKind);
        if (index >= 0)
            _menuPages.RemoveRange(index, _menuPages.Count - index);
    }

    /// <summary>Gets where a page is on the trail, or -1 when it is not on it.</summary>
    private int GetIndex(MenuPageKind menuPageKind)
    {
        return _menuPages.FindIndex(menuPage => menuPage.GetKind() == menuPageKind);
    }

    /// <summary>Keeps the trail right as a page takes over. A page that did not come from the trail starts a new one.</summary>
    private void RecordMoveToPage(IGameState gameState, IMenuPage nextMenuPage)
    {
        if (gameState is IMenuPage menuPage)
        {
            RecordOpening(menuPage, nextMenuPage);
            return;
        }

        if (GetIndex(nextMenuPage.GetKind()) < 0)
            _menuPages.Clear();

        CutBackTo(nextMenuPage.GetKind());
    }
}
