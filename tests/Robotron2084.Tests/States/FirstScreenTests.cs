using Robotron2084.Graphics;
using Robotron2084.States;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;
using Xunit;

namespace Robotron2084.Tests.States;

/// <summary>The program starts on the NOT AI SLOP page once, and on the title page ever after. Port only.</summary>
[Collection("SoundFacade")]
public sealed class FirstScreenTests
{
    /// <summary>A month with no Christmas extras.</summary>
    private const int OrdinaryMonth = 7;

    /// <summary>The page measures its text as it opens, so it needs sprites that are there, though none are drawn.</summary>
    private readonly GameStateParams _gameStateParams =
        TestGameStateParams.Create(new TextureSet(new DistinctTextureSource()), OrdinaryMonth);

    private readonly FakeClosableGameState _titlePage = new();

    /// <summary>What the setting was each time the settings were saved.</summary>
    private readonly List<bool> _savedValues = [];

    [Fact]
    public void TheFirstTime_ItIsTheNotAiSlopPage_AndNothingIsSavedWhileItIsShowing()
    {
        Assert.IsType<NotAiSlopState>(CreateFirstScreen());

        Assert.False(_gameStateParams.GameSettings.NeverShowNotAiSlopPageAgain);
        Assert.Empty(_savedValues);
    }

    [Fact]
    public void WhenThePageIsLeft_ForAnyScreen_ItIsSavedThatItIsNeverShownAgain()
    {
        var gameStateManager = new GameStateManager(CreateFirstScreen());

        gameStateManager.TransitionTo(new FakeClosableGameState());

        Assert.Equal([true], _savedValues);
    }

    [Fact]
    public void OnceThePageHasBeenShown_ItIsTheTitlePage_AndNothingIsSaved()
    {
        _gameStateParams.GameSettings.NeverShowNotAiSlopPageAgain = true;

        Assert.Same(_titlePage, CreateFirstScreen());
        Assert.Empty(_savedValues);
    }

    private IGameState CreateFirstScreen()
    {
        return FirstScreen.Create(_gameStateParams, () => _titlePage,
            () => _savedValues.Add(_gameStateParams.GameSettings.NeverShowNotAiSlopPageAgain));
    }
}
