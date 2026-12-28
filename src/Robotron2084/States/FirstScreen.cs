using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;

namespace Robotron2084.States;

/// <summary>Chooses the screen the program starts on. Port only.</summary>
/// <remarks>It is the NOT AI SLOP page the first time, and the title page every time after that.</remarks>
internal static class FirstScreen
{
    /// <summary>Makes the screen the program starts on.</summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="createTitlePage">Makes the title page.</param>
    /// <param name="saveGameSettings">Saves the settings. Called when the NOT AI SLOP page is left, however it is left.</param>
    /// <returns>The screen.</returns>
    public static IGameState Create(GameStateParams gameStateParams, Func<IGameState> createTitlePage, Action saveGameSettings)
    {
        var gameSettings = gameStateParams.GameSettings;
        if (gameSettings.NeverShowNotAiSlopPageAgain)
            return createTitlePage();

        return new NotAiSlopState(gameStateParams, createTitlePage, () =>
        {
            gameSettings.NeverShowNotAiSlopPageAgain = true;
            saveGameSettings();
        });
    }
}
