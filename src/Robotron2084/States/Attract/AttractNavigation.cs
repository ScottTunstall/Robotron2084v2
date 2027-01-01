using Robotron2084.States.Attract.Models;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Models;

namespace Robotron2084.States.Attract;

/// <summary>
///     Works out which screen of the attract sequence comes next, and which comes before, for the development keys that
///     step through the whole sequence by hand.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no such keys (notes §97, §149).</item>
///         <item>
///             The steps, in order: the title page on its arcade pane, the title page on the port's pane, the pages of the
///             story (<see cref="StoryPageCount" /> of them), the demo game, and the high score tables. After the last
///             step comes the first, and before the first comes the last.
///         </item>
///         <item>
///             The high score tables are one step: one page for each game style, in turn, and then the title page
///             (<see cref="CreateHighScoreTables" />).
///         </item>
///         <item>
///             A step is a number from 0. This class turns a screen into its step number, and a step number into the
///             screen to open. It does not know about keys.
///         </item>
///         <item>
///             Only this class lists the order of the screens. A screen never names the one before or after it.
///         </item>
///     </list>
/// </remarks>
internal static class AttractNavigation
{
    /// <summary>The step of the demo game.</summary>
    public const int DemoStep = FirstStoryPageStep + StoryPageCount;

    /// <summary>The step of the first page of the story.</summary>
    public const int FirstStoryPageStep = 2;

    /// <summary>The step of the high score tables.</summary>
    public const int HighScoresStep = DemoStep + 1;

    /// <summary>How many steps the sequence has.</summary>
    public const int StepCount = HighScoresStep + 1;

    /// <summary>How many pages the story has.</summary>
    public const int StoryPageCount = 7;

    /// <summary>The step of the title page on the arcade's text pane.</summary>
    public const int TitleArcadePaneStep = 0;

    /// <summary>The step of the title page on the port's text pane.</summary>
    public const int TitlePortPaneStep = 1;

    /// <summary>Makes the screen for a step.</summary>
    /// <param name="step">The step.</param>
    /// <param name="gameStateParams">The shared services the screens are made with.</param>
    /// <exception cref="ArgumentOutOfRangeException">The step is not one of the sequence's <see cref="StepCount" /> steps.</exception>
    public static IGameState CreateState(int step, GameStateParams gameStateParams)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(step);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(step, StepCount);

        if (step == TitleArcadePaneStep)
            return new TitleScreenState(gameStateParams, TitleTextPane.Arcade);
        if (step == TitlePortPaneStep)
            return new TitleScreenState(gameStateParams, TitleTextPane.Port);
        if (step == DemoStep)
            return new AttractState(gameStateParams);
        if (step == HighScoresStep)
            return CreateHighScoreTables(gameStateParams);

        var storyPage = step - FirstStoryPageStep + 1;
        return new StorylineState(gameStateParams, storyPage);
    }

    /// <summary>
    ///     Makes the high score tables' pages as the attract cycle shows them: each game style's table in turn, in the order
    ///     of <see cref="HighScorePages.All" />, and then the title page.
    /// </summary>
    /// <param name="gameStateParams">The shared services the screens are made with.</param>
    /// <returns>The first table's page.</returns>
    public static IGameState CreateHighScoreTables(GameStateParams gameStateParams)
    {
        return CreateHighScoreTable(gameStateParams, 0);
    }

    /// <summary>Gets the step after or before a step, wrapping round at either end.</summary>
    /// <param name="step">The step.</param>
    /// <param name="direction">1 for the next step, -1 for the one before.</param>
    public static int GetNeighbourStep(int step, int direction)
    {
        return (step + direction + StepCount) % StepCount;
    }

    /// <summary>Gets the step a screen is on, or null when it is not a screen of the sequence.</summary>
    /// <param name="gameState">The screen.</param>
    public static int? GetStep(IGameState gameState)
    {
        return gameState switch
        {
            TitleScreenState titleScreenState => GetTitleStep(titleScreenState),
            StorylineState storylineState => FirstStoryPageStep + storylineState.GetPage() - 1,
            AttractState => DemoStep,
            WaveClearState { IsAttractMode: true } => DemoStep,
            HighScoreTableState => HighScoresStep,
            _ => null
        };
    }

    /// <summary>Makes one table's page, which hands on to the next table's, or to the title page after the last.</summary>
    private static IGameState CreateHighScoreTable(GameStateParams gameStateParams, int pageIndex)
    {
        var pages = gameStateParams.HighScorePages.All;
        if (pageIndex == pages.Length)
            return new TitleScreenState(gameStateParams);

        return new HighScoreTableState(gameStateParams, pages[pageIndex], () => CreateHighScoreTable(gameStateParams, pageIndex + 1));
    }

    private static int GetTitleStep(TitleScreenState titleScreenState)
    {
        if (titleScreenState.GetShownPane() == TitleTextPane.Port)
            return TitlePortPaneStep;

        return TitleArcadePaneStep;
    }
}
