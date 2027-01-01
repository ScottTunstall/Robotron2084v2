using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Audio.Synthesis;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.Input.Extensions;
using Robotron2084.Palette;
using Robotron2084.Persistence;
using Robotron2084.Platform;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.Startup.Models;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Menus;
using Robotron2084.States.Models;
using Robotron2084.States.ScoreEntry;
using Robotron2084.Tuning;

namespace Robotron2084;

/// <summary>The application shell: it owns the window and the fixed-timestep loop and runs one game state at a time.</summary>
/// <remarks>
///     Port-only (no arcade counterpart). Every state draws into a <see cref="ScreenSize.Width" /> x
///     <see cref="ScreenSize.Height" /> canvas, which is blitted to the window at ONE uniform scale and centred
///     there, so the game screen is never stretched. The window is the canvas at the largest whole multiple that fits
///     the desktop and cannot be resized. Full screen scales the canvas to fit the monitor, less the rows that are empty
///     at its top and bottom (<see cref="HudLayout.EmptyEdgeRows" />), with black bars on whichever sides it does not reach
///     when the monitor is a different shape. A Release build starts in full screen,
///     and any other build in the window. <b>Alt+Enter</b> toggles full screen, <b>Escape</b> goes back (<see cref="BackNavigation" />). It also owns the shared instances every state
///     passes onward:
///     <see cref="TextureSet" />, the input source and the high score store, all created once in LoadContent.
/// </remarks>
/// <seealso cref="Presentation" />
/// <seealso cref="ScreenSize" />
public sealed class RobotronGame : Game
{
    /// <summary>The title of the game's window.</summary>
    private const string WindowTitle = "ScottOTron 2084";

    /// <summary>The function keys that start a game on an attract screen, each with the game it starts.</summary>
    private static readonly (Keys Key, GameMode GameMode)[] StartGameKeys =
    [
        (Keys.F1, GameMode.OnePlayer),
        (Keys.F2, GameMode.TwoPlayerAlternate),
        (Keys.F3, GameMode.TwoPlayerSimultaneous)
    ];

    /// <summary>The game to start straight away, or null to start at the title page.</summary>
    private readonly DirectStart? _directStart;

    private readonly GraphicsDeviceManager _graphicsDeviceManager;

    /// <summary>The one source of random numbers the whole game shares.</summary>
    private readonly Random _random = new();

    private ControlSettings _controlSettings = null!;
    private ControlSettingsStore _controlSettingsStore = null!;

    /// <summary>The font the game draws its text with.</summary>
    private SpriteFont _font = null!;

    private GameSettings _gameSettings = null!;
    private GameSettingsStore _gameSettingsStore = null!;
    private GameStateManager _gameStateManager = null!;
    private GameStateParams _gameStateParams = null!;

    /// <summary>True while the game fills the whole desktop.</summary>
    private bool _isFullScreen;

    private PaletteAnimator _paletteAnimator = null!;
    private IPlayerInputSource _playerInputSource = null!;

    /// <summary>The keyboard as it stood on the previous tick, to tell a press from a hold.</summary>
    private KeyboardState _previousKeyboardState;

    /// <summary>The first controller as it stood on the previous tick, to tell a press from a hold.</summary>
    private GamePadState _previousPadOneState;

    /// <summary>The second controller as it stood on the previous tick, to tell a press from a hold.</summary>
    private GamePadState _previousPadTwoState;

    private RenderTarget2D _renderTarget2D = null!;
    private SpriteBatch _spriteBatch = null!;

    /// <summary>The whole multiple of the canvas the window is when it is not full screen.</summary>
    private int _windowedScale = 1;

    /// <summary>Makes the program.</summary>
    /// <param name="directStart">The game to start straight away, or null to start at the title page.</param>
    public RobotronGame(DirectStart? directStart = null)
    {
        _directStart = directStart;
        if (directStart is not null)
            DeveloperKeys.PlayerInvincible = directStart.IsInvincible;

        _graphicsDeviceManager = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsFixedTimeStep = true; // fixed timestep drives Update(GameTime); gameplay uses per-tick integer math

        // One tick, rounded to the nearest TimeSpan tick. This is exactly MonoGame's own default for 60 a second.
        TargetElapsedTime = TimeSpan.FromTicks(
            (TimeSpan.TicksPerSecond + ArcadeClock.PortTicksPerSecond / 2) / ArcadeClock.PortTicksPerSecond);
    }

    protected override void Draw(GameTime gameTime)
    {
        // 1. Render the ScreenSize.Width x ScreenSize.Height scene (states draw onto the already-cleared target).
        GraphicsDevice.SetRenderTarget(_renderTarget2D);
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
        _gameStateManager.Draw(_spriteBatch, _font);
        _spriteBatch.End();

        // 2. Blit the scene to the window at the canvas's fit: uniform, centred, the bars
        // black. The client area can change at any moment (a dragged window, a monitor
        // switch), so the fit is re-solved here — it is pure arithmetic.
        var canvasBounds = GetCanvasBounds();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp);
        _spriteBatch.Draw(_renderTarget2D, canvasBounds, Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    protected override void Initialize()
    {
        Window.Title = GetWindowTitle();
        Window.AllowUserResizing = false;

        // The window is the canvas at the largest whole multiple that fits the desktop, title bar and all, and it
        // cannot be resized. Full screen (Alt+Enter) scales the canvas to fit the monitor.
        var room = DisplayInfo.GetRoomInsideWindow(Window.Handle);
        _windowedScale = ScreenSize.ComputeMaxIntegerScale(room.X, room.Y);
        ShowInWindow();
        StartFullScreen();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _renderTarget2D = new RenderTarget2D(GraphicsDevice, ScreenSize.Width, ScreenSize.Height);
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = Content.Load<SpriteFont>("Fonts/Default");

        // Arcade-fidelity colour engine: 16-index palette + the six ROM
        // colour processes replayed per tick, and the pixel shader that maps
        // sprite marker colours to the palette indices' live colours. The wall cycles on
        // palette index 11 (RGB process); sprites cycle through the colour-cycle shader
        // (Content/Effects/ColourCycle.fx — notes §3.3, §34).
        GamePalette gamePalette = new();
        _paletteAnimator = new PaletteAnimator(gamePalette, _random);
        var textureSet = new TextureSet(new ContentTextureSource(GraphicsDevice, Content))
        {
            BlitterDraw =
            {
                GamePalette = gamePalette,
                ColourCycleEffect = Content.Load<Effect>("Effects/ColourCycle")
            }
        };
        // The port's control definitions (notes §101) are read from controls.ini at
        // startup and edited by the DEFINE INPUTS page; player 1's are what the menus
        // and the attract sequence read.
        _controlSettingsStore = new ControlSettingsStore();
        _controlSettings = _controlSettingsStore.Load();

        // The GAME ADJUSTMENT settings (notes §131) are read from settings.ini at
        // startup and edited by the settings page (SETTINGS on the menu page); the menu hands them to the
        // next game, so a change is live from the next START.
        _gameSettingsStore = new GameSettingsStore();
        _gameSettings = _gameSettingsStore.Load();
        _playerInputSource = new BoundPlayerInputSource(_controlSettings, 0);
        HighScorePages highScorePages;
        if (_directStart is null)
            highScorePages = HighScorePages.CreateDefault();
        else
            highScorePages = HighScorePages.CreateForDirectStart();

        _gameStateParams = new GameStateParams(textureSet, highScorePages, _controlSettings, _playerInputSource,
            _gameSettings,
            _random, TimeProvider.System, new DemoGameFactory(_random));
        _gameStateManager = new GameStateManager(CreateFirstScreen());

        StartSound();
        StartFamilyChaseMusic();
        StartSpeech();
        if (_directStart is { } directStart)
            StartGameDirectly(directStart);
    }

    /// <summary>Frees what the sound and the speech hold, as the game closes.</summary>
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        Sound.Shutdown();
        Speech.Shutdown();
        base.OnExiting(sender, args);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboardState = Keyboard.GetState();

        if (WasKeyPressed(keyboardState, Keys.Escape))
            BackNavigation.GoBack(_gameStateManager, () => new TitleScreenState(_gameStateParams), Exit);

        HandlePresentationKeys(keyboardState);
        HandleAttractDeveloperKeys(keyboardState);
        HandleStartKeys(keyboardState);
        HandleDeveloperToolsKey(keyboardState);
        HandleTemporaryInvincibilityKey(keyboardState);

        _previousKeyboardState = keyboardState;
        _previousPadOneState = GamePad.GetState(PlayerIndex.One);
        _previousPadTwoState = GamePad.GetState(PlayerIndex.Two);

        // The attract-cycle sound switch (notes §131): while the attract sequence, or a screen before it, is showing and
        // ATTRACT MODE SOUND is off, the sound and speech services ignore every request — a real game keeps its
        // sound and speech. The demo's wave-clear tunnel is part of the attract sequence too: the phony player
        // clearing a wave asks for the wave-end music, and that must obey the setting as well.
        var isAttractSilent = _gameSettings.IsAttractSilent(_gameStateManager.CurrentGameState is IAttractState or IBeforeAttractState
                                                            || _gameStateManager.CurrentGameState is WaveClearState
                                                            {
                                                                IsAttractMode: true
                                                            });
        Sound.AttractMuted = isAttractSilent;
        Speech.AttractMuted = isAttractSilent;

        _paletteAnimator.Update();
        _gameStateManager.Update(gameTime);

        // Asked after the update, so the sound stops on the tick the game does, and is not left held when a paused game is left.
        var isGamePaused = _gameStateManager.CurrentGameState is PlayingState { IsPaused: true };
        Sound.SetPaused(isGamePaused);
        Speech.SetPaused(isGamePaused);

        Sound.SetFamilyChaseMusicVolume(_gameSettings.GetEffectsVolumeShare());
        Sound.Tick();
        Speech.Tick();
        base.Update(gameTime);
    }

    /// <summary>Makes the screen the program starts on.</summary>
    /// <remarks>
    ///     A program started straight into a game is given the title page, which the game replaces before it is ever drawn. The
    ///     NOT AI SLOP page would count as shown without anybody having seen it.
    /// </remarks>
    private IGameState CreateFirstScreen()
    {
        if (_directStart is not null)
            return new TitleScreenState(_gameStateParams);

        return FirstScreen.Create(_gameStateParams, () => new TitleScreenState(_gameStateParams), SaveNotAiSlopPageShown);
    }

    /// <summary>Saves that the NOT AI SLOP page has been shown.</summary>
    /// <remarks>If the file cannot be written the game goes on, as the only harm is that the page is shown again next time.</remarks>
    private void SaveNotAiSlopPageShown()
    {
        try
        {
            _gameSettingsStore.Save(_gameSettings);
        }
        catch (PersistenceException exception)
        {
            Debug.WriteLine($"The NOT AI SLOP page will be shown again: {exception.Message}");
        }
    }

    /// <summary>
    ///     Switches the sound board on (notes §130). Without a sound output the game runs silently.
    /// </summary>
    private void StartSound()
    {
        try
        {
            Sound.Initialise(new SoundBoardAudioSink(new SoundBoard(), Speech.IsBusy,
                _gameSettings.GetEffectsVolumeShare));
        }
        catch (NoAudioHardwareException exception)
        {
            Debug.WriteLine($"No sound: {exception.Message}");
        }
    }

    /// <summary>Loads the looping music for the Extended-mode interlude.</summary>
    private void StartFamilyChaseMusic()
    {
        try
        {
            Sound.InitialiseFamilyChaseMusic(Content.Load<SoundEffect>("Interludes/familychase"));
        }
        catch (NoAudioHardwareException exception)
        {
            Debug.WriteLine($"No family chase music: {exception.Message}");
        }
    }

    /// <summary>Sizes the backbuffer, and with it the window, and switches the screen mode with it.</summary>
    private void ApplyBackBuffer(int width, int height, bool isFullScreen)
    {
        _isFullScreen = isFullScreen;
        _graphicsDeviceManager.PreferredBackBufferWidth = width;
        _graphicsDeviceManager.PreferredBackBufferHeight = height;
        _graphicsDeviceManager.IsFullScreen = isFullScreen;
        _graphicsDeviceManager.ApplyChanges();
    }

    /// <summary>Shows the game in its window.</summary>
    private void ShowInWindow()
    {
        ApplyBackBuffer(ScreenSize.Width * _windowedScale, ScreenSize.Height * _windowedScale, false);
    }

    /// <summary>Shows the game in borderless full screen, at the desktop's own mode.</summary>
    private void ShowFullScreen()
    {
        var desktopSize = DisplayInfo.GetDesktopResolution();
        ApplyBackBuffer(desktopSize.X, desktopSize.Y, true);
    }

    /// <summary>Goes to full screen as the program starts.</summary>
    /// <remarks>
    ///     Only a Release build does this. The .NET SDK defines <c>RELEASE</c> for it, and without that the compiler leaves out
    ///     the call, so a build for debugging stays in the window.
    /// </remarks>
    [Conditional("RELEASE")]
    private void StartFullScreen()
    {
        ShowFullScreen();
    }

    /// <summary>Works out where the canvas goes in the window's current client area.</summary>
    private Rectangle GetCanvasBounds()
    {
        return Presentation.CanvasDestination(Window.ClientBounds.Width, Window.ClientBounds.Height, GetCanvasScaleMode());
    }

    /// <summary>Gets how the canvas is scaled: full screen cuts off the empty rows, unless the screen that is showing uses them.</summary>
    private ScaleMode GetCanvasScaleMode()
    {
        var isTrimmed = _isFullScreen && _gameStateManager.CurrentGameState is not IUntrimmedState;
        return isTrimmed ? ScaleMode.FillTrimmed : ScaleMode.Fill;
    }

    /// <summary>
    ///     The port-only attract dev keys (notes §97, re-keyed in §101, §131 and §137): End the storyline movie,
    ///     Home the demo game, Insert the high score table, Delete the end of a game, and Page Up HELD to
    ///     fast-forward the movie.
    /// </summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    /// <remarks>
    ///     End and Home drop straight into the attract sequence so a scene can be inspected without
    ///     sitting out the title's 12-second idle, and Page Up is how the hulk's walk (movie frame ~2574) is reached
    ///     in seconds rather than after the text crawl. They are live on the attract screens only: Delete also
    ///     clears a line on the DEFINE INPUTS page, so they must not act anywhere else.
    ///     Right and Left step through the whole attract sequence by hand (<see cref="AttractNavigation" />).
    ///     The only function keys are F1, F2 and F3 (start a game) and F10 (the DEVELOPER TOOLS page).
    /// </remarks>
    private void HandleAttractDeveloperKeys(KeyboardState keyboardState)
    {
        var onAttractScreen = _gameStateManager.CurrentGameState is IAttractState;
        HandleAttractNavigationKeys(keyboardState);
        DeveloperKeys.AttractFastForward = onAttractScreen && keyboardState.IsKeyDown(Keys.PageUp);
        if (onAttractScreen)
            OpenAttractScreen(keyboardState);
    }

    /// <summary>Goes straight to the attract screen whose key was pressed, if one was.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private void OpenAttractScreen(KeyboardState keyboardState)
    {
        if (WasKeyPressed(keyboardState, Keys.End))
            _gameStateManager.TransitionTo(new StorylineState(_gameStateParams));
        else if (WasKeyPressed(keyboardState, Keys.Home))
            _gameStateManager.TransitionTo(new AttractState(_gameStateParams));
        else if (WasKeyPressed(keyboardState, Keys.Insert))
            _gameStateManager.TransitionTo(AttractNavigation.CreateHighScoreTables(_gameStateParams));
        else if (WasKeyPressed(keyboardState, Keys.Delete))
            StartEndOfGameFlow();
    }

    /// <summary>
    ///     Right (or a controller's pad right) goes on to the next screen of the attract sequence and Left (or pad left) back
    ///     to
    ///     the one before (port only).
    ///     They are live on the attract screens, and on the demo game's wave-clear screen.
    /// </summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private void HandleAttractNavigationKeys(KeyboardState keyboardState)
    {
        var step = AttractNavigation.GetStep(_gameStateManager.CurrentGameState);
        if (step is not { } currentStep)
            return;

        var direction = GetNavigationDirection(keyboardState);
        if (direction == 0)
            return;

        var nextStep = AttractNavigation.GetNeighbourStep(currentStep, direction);
        _gameStateManager.TransitionTo(AttractNavigation.CreateState(nextStep, _gameStateParams));
    }

    /// <summary>Gets which way through the attract sequence was asked for: 1 for on, -1 for back, and 0 for neither.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private int GetNavigationDirection(KeyboardState keyboardState)
    {
        if (WasKeyPressed(keyboardState, Keys.Right) || WasPadPressed(Buttons.DPadRight))
            return 1;

        if (WasKeyPressed(keyboardState, Keys.Left) || WasPadPressed(Buttons.DPadLeft))
            return -1;

        return 0;
    }

    /// <summary>
    ///     The DEVELOPER TOOLS page (port-only): F10 opens it from EVERY screen — the attract cycle, a
    ///     game in play, anything — and it is the one page F10 closes back to the title. The three
    ///     service pages (GAME ADJUSTMENT, DEFINE INPUTS, SOUND TEST) take F10 themselves, to the
    ///     DEVELOPER TOOLS page and back, because each has work to do on the way out: the settings and
    ///     the control definitions are written to their files, and the sound test silences the board.
    /// </summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private void HandleDeveloperToolsKey(KeyboardState keyboardState)
    {
        if (!WasKeyPressed(keyboardState, Keys.F10))
            return;

        // The page's own F10 closes it, and the service pages handle their own way out.
        if (_gameStateManager.CurrentGameState is DeveloperToolsState or SettingsState or DefineInputsState
            or SoundTestState or SpeechTestState)
            return;

        _gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams, _controlSettingsStore,
            _gameSettingsStore));
    }

    /// <summary>
    ///     Gets the title of the window: the game's name, and a note while the player cannot be killed (TEMPORARY, with
    ///     the Tab key).
    /// </summary>
    private static string GetWindowTitle()
    {
        return DeveloperKeys.PlayerInvincible ? WindowTitle + " - INVINCIBLE" : WindowTitle;
    }

    /// <summary>
    ///     TEMPORARY: the Tab key switches the player's invincibility on and off, and the window's title says when it is
    ///     on.
    /// </summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private void HandleTemporaryInvincibilityKey(KeyboardState keyboardState)
    {
        if (!WasKeyPressed(keyboardState, Keys.Tab))
            return;

        DeveloperKeys.PlayerInvincible = !DeveloperKeys.PlayerInvincible;
        Window.Title = GetWindowTitle();
    }

    /// <summary>The port-only presentation key: Alt+Enter toggles full screen.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private void HandlePresentationKeys(KeyboardState keyboardState)
    {
        if (keyboardState.IsAltHeld() && WasKeyPressed(keyboardState, Keys.Enter))
            ToggleFullScreen();
    }

    /// <summary>
    ///     The keys live on EVERY attract screen: F1 starts a one player game, F2 a two player game with the players
    ///     taking turns and F3 a two player game with both playing at once, when the game style has one
    ///     (<see cref="PlayableGameModes" />); Enter opens the menu page
    ///     (<see cref="MainMenuState" />); and 5 drops a coin in the slot (the port has no credits, so it only makes the
    ///     coin sound, one of the eight at random).
    ///     F10 is NOT one of them: it opens the DEVELOPER TOOLS page from every screen, attract screens
    ///     included (see <see cref="HandleDeveloperToolsKey" />). No other function key does anything.
    /// </summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    /// <remarks>
    ///     Handling them here rather than in each screen means the attract movie, the demo and the high score table can
    ///     all be interrupted. Alt+Enter is the full-screen key, so Enter with Alt held does not open the menu.
    /// </remarks>
    private void HandleStartKeys(KeyboardState keyboardState)
    {
        if (_gameStateManager.CurrentGameState is not IAttractState)
            return;

        if (WasKeyPressed(keyboardState, Keys.D5))
        {
            Sound.PlayCoin(_random);
            return;
        }

        if (GetChosenGameMode(keyboardState) is { } gameMode)
        {
            _gameStateManager.TransitionTo(PlayingState.CreateNewGame(_gameStateParams, _gameSettings, gameMode));
            return;
        }

        if (WasKeyPressed(keyboardState, Keys.Enter) && !keyboardState.IsAltHeld())
            _gameStateManager.TransitionTo(new MainMenuState(_gameStateParams, _gameSettingsStore));
    }

    /// <summary>Gets the kind of game whose start key was pressed, if the game style has it.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private GameMode? GetChosenGameMode(KeyboardState keyboardState)
    {
        for (var i = 0; i < StartGameKeys.Length; i++)
        {
            var (key, gameMode) = StartGameKeys[i];
            if (WasKeyPressed(keyboardState, key) && PlayableGameModes.IsPlayable(_gameSettings.GameStyle, gameMode))
                return gameMode;
        }

        return null;
    }

    /// <summary>Drops straight into the end of a game, with a score that has to qualify (notes §116).</summary>
    /// <remarks>
    ///     The GAME OVER page, the CONG initials screen and the table are otherwise a whole game away,
    ///     which is how the ceremony was verified.
    /// </remarks>
    private void StartEndOfGameFlow()
    {
        var gameSession = GameSession.CreateNewGame(GameMode.OnePlayer, _playerInputSource,
            controlSettings: _controlSettings,
            gameSettings: _gameSettings);
        gameSession.GetCurrent().ScoreBoard.SetScore(DeveloperKeys.QualifyingScore);
        _gameStateManager.TransitionTo(GameOverState.CreateFromSession(_gameStateParams, gameSession));
    }

    /// <summary>
    ///     Starts the game the program was asked to start with. It has settings of its own, so its game style is never saved
    ///     over
    ///     the one chosen on the menu page.
    /// </summary>
    /// <param name="directStart">The game.</param>
    private void StartGameDirectly(DirectStart directStart)
    {
        var gameSettings = _gameSettingsStore.Load();
        gameSettings.GameStyle = directStart.GameStyle ?? gameSettings.GameStyle;
        _gameStateManager.TransitionTo(PlayingState.CreateNewGame(_gameStateParams, gameSettings, directStart.GameMode, directStart.Wave));
    }

    /// <summary>
    ///     Switches the speech voices on. They are separate from the sound board, so nothing the board plays can stop
    ///     them.
    /// </summary>
    private void StartSpeech()
    {
        try
        {
            Speech.Initialise(SpeechVoices.CreateRobotVoice(Content, _gameSettings),
                SpeechVoices.CreateGeneralVoice(Content, _gameSettings));
        }
        catch (NoAudioHardwareException exception)
        {
            Debug.WriteLine($"No speech: {exception.Message}");
        }
    }

    /// <summary>Switches between the windowed window and borderless full screen at the desktop's own mode.</summary>
    private void ToggleFullScreen()
    {
        if (_isFullScreen)
            ShowInWindow();
        else
            ShowFullScreen();
    }

    /// <summary>True on the tick a button goes down on either controller.</summary>
    private bool WasPadPressed(Buttons button)
    {
        var isPadOnePressed = GamePad.GetState(PlayerIndex.One).IsButtonDown(button) &&
                              !_previousPadOneState.IsButtonDown(button);
        var isPadTwoPressed = GamePad.GetState(PlayerIndex.Two).IsButtonDown(button) &&
                              !_previousPadTwoState.IsButtonDown(button);
        return isPadOnePressed || isPadTwoPressed;
    }

    /// <summary>True on the tick <paramref name="key" /> goes down (press, not hold).</summary>
    private bool WasKeyPressed(KeyboardState keyboardState, Keys key)
    {
        return !_previousKeyboardState.IsKeyDown(key) && keyboardState.IsKeyDown(key);
    }
}
