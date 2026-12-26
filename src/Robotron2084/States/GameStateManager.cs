using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.States;

/// <summary>Holds the current state and forwards update/draw; transitions replace <see cref="CurrentGameState" />.</summary>
/// <remarks>
///     A screen that is left is closed first when it is an <see cref="IClosableGameState" />, so whatever it changed that
///     other screens share (such as the palette) is put back however it is left. There is always a current state: the
///     manager refuses to be made, or to move on, without one. It keeps the trail of pages the player came through
///     (<see cref="PageTrail" />), so they can go back.
/// </remarks>
public sealed class GameStateManager
{
    private readonly PageTrail _pageTrail = new();

    /// <summary>Makes a manager that starts on a state.</summary>
    /// <param name="firstGameState">The state to start on.</param>
    /// <exception cref="ArgumentNullException">The state is null.</exception>
    public GameStateManager(IGameState firstGameState)
    {
        ArgumentNullException.ThrowIfNull(firstGameState);

        CurrentGameState = firstGameState;
    }

    /// <summary>The state that is being updated and drawn.</summary>
    public IGameState CurrentGameState { get; private set; }

    /// <summary>Draws the current state.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="font">The font for the text the state draws.</param>
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        CurrentGameState.Draw(spriteBatch, font);
    }

    /// <summary>Closes the current state, if it needs closing, and makes another the current one.</summary>
    /// <param name="nextGameState">The state to move to.</param>
    /// <exception cref="ArgumentNullException">The state is null. The current state is left as it was.</exception>
    public void TransitionTo(IGameState nextGameState)
    {
        ArgumentNullException.ThrowIfNull(nextGameState);

        _pageTrail.RecordMove(CurrentGameState, nextGameState);
        Show(nextGameState);
    }

    /// <summary>
    ///     Opens a screen from a page, so that going back from the screen comes to the page again.
    ///     <see cref="TransitionTo" /> does this only when the next screen is a page as well.
    /// </summary>
    /// <param name="menuPage">The page the screen is opened from.</param>
    /// <param name="nextGameState">The screen to open.</param>
    /// <exception cref="ArgumentNullException">Either is null. The current state is left as it was.</exception>
    public void OpenFromPage(IMenuPage menuPage, IGameState nextGameState)
    {
        ArgumentNullException.ThrowIfNull(menuPage);
        ArgumentNullException.ThrowIfNull(nextGameState);

        _pageTrail.RecordOpening(menuPage, nextGameState);
        Show(nextGameState);
    }

    /// <summary>Says whether there is a page to go back to.</summary>
    public bool HasPreviousPage()
    {
        return _pageTrail.HasPreviousPage();
    }

    /// <summary>Goes back to the page the player was on before, as they left it.</summary>
    /// <exception cref="InvalidOperationException">There is none. Ask <see cref="HasPreviousPage" /> first.</exception>
    public void GoBackToPreviousPage()
    {
        var previousPage = _pageTrail.GetPreviousPage();
        _pageTrail.RemovePreviousPage();
        Show(previousPage.CreateReopened());
    }

    /// <summary>Updates the current state.</summary>
    /// <param name="gameTime">How much time has passed since the last update.</param>
    public void Update(GameTime gameTime)
    {
        CurrentGameState.Update(gameTime, this);
    }

    /// <summary>Closes the current state, if it needs closing, and puts another in its place.</summary>
    private void Show(IGameState nextGameState)
    {
        if (CurrentGameState is IClosableGameState closableGameState)
            closableGameState.Close();

        CurrentGameState = nextGameState;
    }
}
