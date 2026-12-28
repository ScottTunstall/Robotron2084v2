using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Persistence;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Models;
using Robotron2084.States.SpriteTest;
using Robotron2084.Tests.Input;
using Xunit;

namespace Robotron2084.Tests.States.DeveloperTools;

/// <summary>The DEVELOPER TOOLS page and the test pages it opens can be used, and left, with a controller alone.</summary>
public sealed class TestPagesJoypadTests
{
    /// <summary>The place of SPRITE TEST in the DEVELOPER TOOLS page's list, counting from 0.</summary>
    private const int SpriteTestLine = 12;

    private static readonly InputSnapshot StickDown = TestSnapshots.WithPad(TestPads.Pad(new Vector2(0, -1)));

    [Fact]
    public void OnTheDeveloperToolsPage_TheStickMovesTheCursor_AndAOpensThePage()
    {
        var page = new DeveloperToolsState(CreateGameStateParams());
        var gameStateManager = new GameStateManager(page);
        page.HandleInput(TestSnapshots.Nothing, gameStateManager);

        for (var push = 0; push < SpriteTestLine; push++)
            Press(input => page.HandleInput(input, gameStateManager), StickDown);

        Assert.Equal(SpriteTestLine, page.Line);

        Press(input => page.HandleInput(input, gameStateManager), Button(Buttons.A));

        Assert.IsType<SpriteTestState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void TheDeveloperToolsPage_ClosesWithF10OrB_AndNotWithA()
    {
        Assert.True(DeveloperToolsState.WasClosePressed(new InputPresses(TestSnapshots.WithKeys(Keys.F10), TestSnapshots.Nothing)));
        Assert.True(DeveloperToolsState.WasClosePressed(new InputPresses(Button(Buttons.B), TestSnapshots.Nothing)));
        Assert.False(DeveloperToolsState.WasClosePressed(new InputPresses(Button(Buttons.A), TestSnapshots.Nothing)));
    }

    [Fact]
    public void OnTheSpriteTestPage_TheShouldersChoose_AndBGoesBack()
    {
        var page = new SpriteTestState(CreateGameStateParams());
        var gameStateManager = new GameStateManager(page);
        page.HandleInput(TestSnapshots.Nothing, gameStateManager);

        Press(input => page.HandleInput(input, gameStateManager), Button(Buttons.RightShoulder));
        Assert.Equal(1, page.Index);

        Press(input => page.HandleInput(input, gameStateManager), StickDown);
        Assert.Equal(1, page.Index);

        page.HandleInput(Button(Buttons.B), gameStateManager);
        Assert.IsType<DeveloperToolsState>(gameStateManager.CurrentGameState);
    }

    [Fact]
    public void OnTheSpriteTestPage_UpAndDownChoose_UnlessCtrlIsHeld()
    {
        var page = new SpriteTestState(CreateGameStateParams());
        var gameStateManager = new GameStateManager(page);
        page.HandleInput(TestSnapshots.Nothing, gameStateManager);

        Press(input => page.HandleInput(input, gameStateManager), TestSnapshots.WithKeys(Keys.Down));
        Press(input => page.HandleInput(input, gameStateManager), TestSnapshots.WithKeys(Keys.Down));
        Press(input => page.HandleInput(input, gameStateManager), TestSnapshots.WithKeys(Keys.Up));
        Assert.Equal(1, page.Index);

        Press(input => page.HandleInput(input, gameStateManager), TestSnapshots.WithKeys(Keys.LeftControl, Keys.Down));
        Assert.Equal(1, page.Index);
    }

    [Fact]
    public void OnTheSoundTestPage_TheStickGoesOn_AndBGoesBack()
    {
        var page = new SoundTestState(CreateGameStateParams());
        var gameStateManager = new GameStateManager(page);
        page.HandleInput(TestSnapshots.Nothing, gameStateManager);
        var first = page.GetCurrentSoundTestEntry();

        Press(input => page.HandleInput(input, gameStateManager), StickDown);
        Assert.NotEqual(first, page.GetCurrentSoundTestEntry());

        page.HandleInput(Button(Buttons.B), gameStateManager);
        Assert.IsType<DeveloperToolsState>(gameStateManager.CurrentGameState);
    }

    [Theory]
    [InlineData(SpeechFolders.Gorf)]
    [InlineData(SpeechFolders.Berzerk)]
    public void OnASpeechTestPage_TheStickGoesOn_AndBGoesBack(string folder)
    {
        var page = new SpeechTestState(CreateGameStateParams(), folder);
        var gameStateManager = new GameStateManager(page);
        page.HandleInput(TestSnapshots.Nothing, gameStateManager);
        var first = page.GetCurrentLineName();

        Press(input => page.HandleInput(input, gameStateManager), StickDown);
        Assert.NotEqual(first, page.GetCurrentLineName());

        page.HandleInput(Button(Buttons.B), gameStateManager);
        Assert.IsType<DeveloperToolsState>(gameStateManager.CurrentGameState);
    }

    /// <summary>One button is down on the first controller.</summary>
    private static InputSnapshot Button(Buttons button)
    {
        return TestSnapshots.WithPad(TestPads.WithButton(button));
    }

    /// <summary>Makes the pages' shared services.</summary>
    private static GameStateParams CreateGameStateParams()
    {
        return new GameStateParams(TestTextures.SharedTextureSet, TestHighScorePages.Create(), ControlSettings.CreateDefaults(),
            new FakeInputSource(), GameSettings.CreateFactoryDefaults(), new Random(1), TimeProvider.System, new DemoGameFactory(new Random(1)));
    }

    /// <summary>Gives a page one tick with something pressed, then one with it let go.</summary>
    private static void Press(Action<InputSnapshot> handleInput, InputSnapshot pressed)
    {
        handleInput(pressed);
        handleInput(TestSnapshots.Nothing);
    }
}
