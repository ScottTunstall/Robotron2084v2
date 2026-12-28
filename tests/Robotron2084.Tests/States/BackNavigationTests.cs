using Microsoft.Xna.Framework.Input;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Menus;
using Robotron2084.States.Menus.Models;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;
using Robotron2084.Tests.Input;
using Robotron2084.Tests.States.Attract;
using Xunit;

namespace Robotron2084.Tests.States;

/// <summary>Going back goes to the page the player was on before, and leaves a game alone. Port only.</summary>
[Collection("SoundFacade")]
public sealed class BackNavigationTests
{
    /// <summary>The place of SETTINGS in the menu page's list, counting from 0.</summary>
    private const int SettingsLine = 3;

    /// <summary>The place of STORY in the DEVELOPER TOOLS page's list, counting from 0.</summary>
    private const int StoryLine = 4;

    /// <summary>The place of SPRITE TEST in the DEVELOPER TOOLS page's list, counting from 0.</summary>
    private const int SpriteTestLine = 11;

    private readonly GameStateManager _gameStateManager;

    private readonly GameStateParams _gameStateParams =
        HighScorePagesTests.CreateGameStateParams(TestHighScorePages.Create(), GameStyle.Classic);

    /// <summary>Stands in for the title page, which cannot be made without its textures.</summary>
    private readonly FakeClosableGameState _titlePage = new();

    private int _exitCount;

    /// <summary>Starts each test on a screen of the attract sequence.</summary>
    public BackNavigationTests()
    {
        _gameStateManager = new GameStateManager(CreateAttractScreen());
    }

    [Fact]
    public void FromTheAttractSequence_TheProgramEnds()
    {
        GoBack();

        Assert.Equal(1, _exitCount);
    }

    [Fact]
    public void FromTheMenuPage_ItIsTheTitlePage_AndTheProgramGoesOn()
    {
        _gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));

        GoBack();

        Assert.Same(_titlePage, _gameStateManager.CurrentGameState);
        Assert.Equal(0, _exitCount);
    }

    [Fact]
    public void FromASettingsPage_ItIsTheMenuPage_WithTheCursorWhereItWasLeft()
    {
        OpenGameAdjustmentFromTheMenuPage();

        GoBack();

        Assert.Equal(SettingsLine, Assert.IsType<MainMenuState>(_gameStateManager.CurrentGameState).Line);
    }

    [Fact]
    public void AfterSwitchingToDeveloperTools_EachPageIsGoneBackThroughOnce()
    {
        OpenGameAdjustmentFromTheMenuPage();
        _gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams));

        GoBack();
        Assert.IsType<SettingsState>(_gameStateManager.CurrentGameState);
        GoBack();
        Assert.IsType<MainMenuState>(_gameStateManager.CurrentGameState);
        GoBack();
        Assert.Same(_titlePage, _gameStateManager.CurrentGameState);
    }

    [Fact]
    public void ReturningToAPageAlreadyOnTheTrail_CutsTheTrailBackToIt()
    {
        var developerToolsState = new DeveloperToolsState(_gameStateParams);
        _gameStateManager.TransitionTo(developerToolsState);
        _gameStateManager.OpenFromPage(developerToolsState,
            new DefineInputsState(_gameStateParams, new ControlSettingsStore()));
        _gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams));

        GoBack();

        Assert.Same(_titlePage, _gameStateManager.CurrentGameState);
    }

    [Theory]
    [InlineData(StoryLine)]
    [InlineData(SpriteTestLine)]
    public void FromAScreenOpenedOnTheDeveloperToolsPage_ItIsThatPage_OnTheSameLine(int line)
    {
        var developerToolsState = OpenDeveloperToolsLine(line);
        Assert.NotSame(developerToolsState, _gameStateManager.CurrentGameState);

        GoBack();

        Assert.Equal(line, Assert.IsType<DeveloperToolsState>(_gameStateManager.CurrentGameState).Line);
        Assert.Equal(0, _exitCount);
    }

    [Fact]
    public void WhenTheAttractSequenceMovesOnByItself_TheDeveloperToolsPageIsStillGoneBackTo()
    {
        OpenDeveloperToolsLine(StoryLine);
        _gameStateManager.TransitionTo(CreateAttractScreen());

        GoBack();

        Assert.IsType<DeveloperToolsState>(_gameStateManager.CurrentGameState);
    }

    [Fact]
    public void WhenTheScreenBeforeTheAttractSequenceMovesOnByItself_TheDeveloperToolsPageIsStillGoneBackTo()
    {
        var developerToolsState = new DeveloperToolsState(_gameStateParams);
        _gameStateManager.TransitionTo(developerToolsState);
        _gameStateManager.OpenFromPage(developerToolsState,
            new NotAiSlopState(TestGameStateParams.Create(), CreateAttractScreen, new NotAiSlopScene(default)));
        _gameStateManager.TransitionTo(CreateAttractScreen());

        GoBack();

        Assert.IsType<DeveloperToolsState>(_gameStateManager.CurrentGameState);
    }

    [Fact]
    public void WhenAPageIsLeftForTheAttractSequence_TheTrailIsForgotten()
    {
        OpenGameAdjustmentFromTheMenuPage();
        _gameStateManager.TransitionTo(CreateAttractScreen());

        GoBack();

        Assert.Equal(1, _exitCount);
    }

    [Fact]
    public void FromAGame_NothingIsLeft()
    {
        _gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
        var playingState = PlayingState.CreateNewGame(_gameStateParams.ControlSettings, _gameStateParams.GameSettings,
            GameMode.OnePlayer,
            _gameStateParams.TextureSet, _gameStateParams.HighScorePages, _gameStateParams.Random);
        _gameStateManager.TransitionTo(playingState);

        GoBack();

        Assert.Same(playingState, _gameStateManager.CurrentGameState);
        Assert.Equal(0, _exitCount);
    }

    [Fact]
    public void WhileAnInputIsBeingDefined_ThePageStays_AndEscapeOnlyStopsTheWait()
    {
        _gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
        var defineInputsState = new DefineInputsState(_gameStateParams, new ControlSettingsStore());
        _gameStateManager.TransitionTo(defineInputsState);
        defineInputsState.HandleInput(TestSnapshots.Nothing, _gameStateManager);
        defineInputsState.HandleInput(TestSnapshots.WithKeys(Keys.Enter), _gameStateManager);
        Assert.True(defineInputsState.IsWaitingForInput());

        GoBack();
        Assert.Same(defineInputsState, _gameStateManager.CurrentGameState);

        defineInputsState.HandleInput(TestSnapshots.WithKeys(Keys.Escape), _gameStateManager);
        Assert.False(defineInputsState.IsWaitingForInput());

        GoBack();
        Assert.IsType<MainMenuState>(_gameStateManager.CurrentGameState);
    }

    /// <summary>Makes a screen of the attract sequence.</summary>
    private HighScoreTableState CreateAttractScreen()
    {
        return new HighScoreTableState(_gameStateParams, _gameStateParams.HighScorePages.Get(GameStyle.Classic),
            () => _titlePage);
    }

    private void GoBack()
    {
        BackNavigation.GoBack(_gameStateManager, () => _titlePage, () => _exitCount++);
    }

    private DeveloperToolsState OpenDeveloperToolsLine(int line)
    {
        var developerToolsState = new DeveloperToolsState(_gameStateParams);
        _gameStateManager.TransitionTo(developerToolsState);
        developerToolsState.HandleInput(TestSnapshots.Nothing, _gameStateManager);
        for (var press = 0; press < line; press++)
        {
            developerToolsState.HandleInput(TestSnapshots.WithKeys(Keys.Down), _gameStateManager);
            developerToolsState.HandleInput(TestSnapshots.Nothing, _gameStateManager);
        }

        developerToolsState.HandleInput(TestSnapshots.WithKeys(Keys.Enter), _gameStateManager);
        return developerToolsState;
    }

    /// <summary>Opens the menu page and chooses SETTINGS on it.</summary>
    private void OpenGameAdjustmentFromTheMenuPage()
    {
        var mainMenuState = new MainMenuState(_gameStateParams);
        _gameStateManager.TransitionTo(mainMenuState);
        mainMenuState.Choose(MainMenuLine.Settings, _gameStateManager);
    }
}
