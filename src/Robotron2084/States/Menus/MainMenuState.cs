using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.Palette;
using Robotron2084.Persistence;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Menus.Models;
using Robotron2084.States.Models;

namespace Robotron2084.States.Menus;

/// <summary>
///     The menu page: the title page's logo over the CLASSIC or EXTENDED choice, the game to start, the input
///     definitions, the settings and the developer tools. It works like the GAME ADJUSTMENT page: a row for each choice,
///     with its value beside it.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade starts a game from its START buttons.</item>
///         <item>
///             Keys: Up and Down, or a controller's pad or left stick, move the cursor. Left and Right, or a controller's
///             pad
///             left and right, change the value of the row the cursor is on (coding standards UI-1): the game for one
///             player, for two players in turn, or for two players at once; or CLASSIC or EXTENDED. Enter or a
///             controller's A button does what the row says: starts the game shown, switches the style, or opens a page.
///         </item>
///         <item>
///             The only function keys are shortcuts to start a game. F1, F2 and F3 start a one player, two player
///             (alternate) and two player
///             (simultaneous) game at once, when the game style has that game (<see cref="PlayableGameModes" />).
///             F10 is the game's own key
///             for the DEVELOPER TOOLS page on every screen, so this page does not handle it.
///         </item>
///         <item>
///             The game style is saved as soon as it changes. The game shown starts as one player each time the page
///             opens, unless the player has come back to it.
///         </item>
///         <item>Left alone for <see cref="IdleSeconds" />, the page goes back to the title, and the attract cycle runs.</item>
///         <item>
///             The title page's "ROBOTRON: 2084" logo is at the top, on black, with the rows and the instructions
///             below it. Each time the page opens, the large title letters form up one after another as they do on the
///             title page, in the title page's first colours, a red body on a yellow rim, which do not cycle here; "2084"
///             goes up in its own colours once they have settled. The row the cursor is on strobes, as on the DEVELOPER
///             TOOLS page.
///         </item>
///         <item>
///             The cursor is player 1, who runs up or down to the row that is selected (<see cref="PlayerMenuCursor" />
///             ). Left alone for <see cref="TapIdleSeconds" />, he taps his foot.
///         </item>
///     </list>
/// </remarks>
public sealed class MainMenuState : IClosableGameState, IMenuPage
{
    private const string ChooseLine = "ENTER - DO IT   ESC - BACK";

    private const int ChooseLineRow = 348;

    /// <summary>The gap between the cursor and the start of the rows, in port pixels.</summary>
    private const int CursorGap = 8;

    /// <summary>Where the first row of the menu is, in port pixels from the top.</summary>
    private const int FirstLineRow = 190;

    /// <summary>How long the page waits with no key or button pressed before going back to the title, in seconds.</summary>
    private const int IdleSeconds = 30;

    /// <summary>The top of the large title letters, "ROBOTRON:", in port pixels from the top.</summary>
    private const int LargeTitleLettersRow = 28;

    /// <summary>The gap from one row of the menu to the next, in port pixels.</summary>
    private const int LineStep = 26;

    /// <summary>
    ///     The top of the "2084" mark, in port pixels from the top: as far below the large title letters as it is on the
    ///     title page.
    /// </summary>
    private const int Logo2084Row = LargeTitleLettersRow + 66;

    private const string SelectLine = "UP DOWN - SELECT   LEFT RIGHT - CHANGE";

    private const int SelectLineRow = 330;

    /// <summary>
    ///     The sound board's number for the sound played whenever an option on the page is selected: ED12 (see
    ///     <see cref="BoardSounds" />).
    /// </summary>
    /// <remarks>Port only.</remarks>
    private const int SelectSoundNumber = 0x0C;

    /// <summary>
    ///     The palette index of the rows and the instructions: white. The page puts it back on its usual value
    ///     when it opens, since the screen it came from may have left it holding anything.
    /// </summary>
    private const int TextPaletteIndex = 9;

    /// <summary>How long the page waits with no key or button pressed before player 1 taps his foot, in seconds.</summary>
    /// <remarks>Port only.</remarks>
    private const int TapIdleSeconds = 5;

    /// <summary>The gap between the longest label of a row that has a value and the values, in port pixels.</summary>
    private const int ValueGap = 24;

    /// <summary>The function keys that start a game at once, each with the game it starts.</summary>
    private static readonly (Keys Key, GameMode GameMode)[] GameModeKeys =
    [
        (Keys.F1, GameMode.OnePlayer),
        (Keys.F2, GameMode.TwoPlayerAlternate),
        (Keys.F3, GameMode.TwoPlayerSimultaneous)
    ];

    /// <summary>The colour of the large title letters' body: red, the first of the title page's colours.</summary>
    private static readonly Color LargeTitleLettersCoreColour =
        RobotronColour.CreateFromByte(PresentationPagePalette.PageColours[0]);

    /// <summary>The colour of the large title letters' rim: yellow, the last of the title page's colours.</summary>
    private static readonly Color LargeTitleLettersRimColour =
        RobotronColour.CreateFromByte(PresentationPagePalette.PageColours[^1]);

    /// <summary>The menu's rows, in order. The game style comes first, because it decides which games the row below it offers.</summary>
    private static readonly MainMenuLine[] Lines =
    [
        MainMenuLine.GameStyle,
        MainMenuLine.StartGame,
        MainMenuLine.DefineInputs,
        MainMenuLine.Settings,
        MainMenuLine.DeveloperTools
    ];

    private readonly DefineInputsHighlight _defineInputsHighlight = new();
    private readonly GameSettingsStore _gameSettingsStore;
    private readonly GameStateParams _gameStateParams;
    private readonly TimeSpan _idleDuration = TimeSpan.FromSeconds(IdleSeconds);
    private readonly TextureSet _textureSet;
    private GameMode _gameMode;

    private TimeSpan _idleElapsed;

    /// <summary>The large title letters forming up, or null until the page is first drawn (see <see cref="DrawLogo" />).</summary>
    private LargeTitleLetterAppear? _largeTitleLetterAppear;

    private InputSnapshot _previousSnapshot;

    /// <summary>Opens the page with the cursor on its first row.</summary>
    /// <param name="gameStateParams">The attract screens' shared services.</param>
    /// <param name="gameSettingsStore">Where the game style is saved when it changes, and what SETTINGS hands on.</param>
    public MainMenuState(GameStateParams gameStateParams, GameSettingsStore? gameSettingsStore = null)
        : this(gameStateParams, gameSettingsStore, 0, GameMode.OnePlayer)
    {
    }

    /// <summary>Opens the page on a row, with a game shown.</summary>
    /// <param name="gameStateParams">The attract screens' shared services.</param>
    /// <param name="gameSettingsStore">Where the game style is saved when it changes, and what SETTINGS hands on.</param>
    /// <param name="line">The place in the menu of the row the cursor starts on, counting from 0.</param>
    /// <param name="gameMode">The game shown on the PLAYER MODE row.</param>
    private MainMenuState(GameStateParams gameStateParams, GameSettingsStore? gameSettingsStore, int line,
        GameMode gameMode)
    {
        Line = line;
        _gameMode = gameMode;
        PlayerMenuCursor = new PlayerMenuCursor(GetRowY(line));
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _gameSettingsStore = gameSettingsStore ?? new GameSettingsStore();
        _previousSnapshot = InputSnapshot.Read();

        if (_textureSet.BlitterDraw.GamePalette is not { } palette)
            return;

        palette.ResetToDefault(TextPaletteIndex);
        _defineInputsHighlight.Start(palette);
    }

    /// <summary>The game shown on the PLAYER MODE row (test hook).</summary>
    internal GameMode GameMode => _gameMode;

    /// <summary>The place in the menu of the row the cursor is on, counting from 0.</summary>
    internal int Line { get; private set; }

    /// <summary>The player who runs to the row the cursor is on (test hook).</summary>
    internal PlayerMenuCursor PlayerMenuCursor { get; }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        DrawLogo(spriteBatch);

        var labelColumn = GetLabelColumn();
        var valueColumn = labelColumn + GetWidestValueRowLabelWidth() + ValueGap;
        PlayerMenuCursor.Draw(spriteBatch, _textureSet, labelColumn - GetCursorWidth(),
            ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.FontSmallTextures[0].Height));
        for (var index = 0; index < Lines.Length; index++)
        {
            var y = GetRowY(index);
            var paletteIndex = TextPaletteIndex;
            if (index == Line)
                paletteIndex = DefineInputsHighlight.PaletteIndex;

            _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, GetLabel(Lines[index]), labelColumn, y, paletteIndex);
            _textureSet.ArcadeText.DrawSmallFontText(spriteBatch,
                GetValue(Lines[index], _gameMode, _gameStateParams.GameSettings.GameStyle),
                valueColumn, y, paletteIndex);
        }

        DrawCentredSmallText(spriteBatch, SelectLine, SelectLineRow);
        DrawCentredSmallText(spriteBatch, ChooseLine, ChooseLineRow);
    }

    /// <summary>Puts the palette index the highlight used back on the game's usual colour when the page is left.</summary>
    public void Close()
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Stop(palette);
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Update(palette);

        _largeTitleLetterAppear?.Update();

        var now = InputSnapshot.Read();
        _idleElapsed += gameTime.ElapsedGameTime;
        if (IsAnyKeyOrButtonPressed(now))
            _idleElapsed = TimeSpan.Zero;

        var isLeaving = HandleShortcuts(now, gameStateManager) || HandleCursorKeys(now, gameStateManager);
        _previousSnapshot = now;
        if (isLeaving)
            return;

        PlayerMenuCursor.Update(GetRowY(Line), _idleElapsed >= TimeSpan.FromSeconds(TapIdleSeconds));
        if (_idleElapsed >= _idleDuration)
            gameStateManager.TransitionTo(new TitleScreenState(_gameStateParams));
    }

    /// <inheritdoc />
    public IMenuPage CreateReopened()
    {
        return new MainMenuState(_gameStateParams, _gameSettingsStore, Line, _gameMode);
    }

    /// <inheritdoc />
    public MenuPageKind GetKind()
    {
        return MenuPageKind.MainMenu;
    }

    /// <summary>Gets the words at the left of a row: what it is, and the function keys that are its shortcuts.</summary>
    /// <param name="line">The row.</param>
    /// <returns>The words, in characters the small font has.</returns>
    internal static string GetLabel(MainMenuLine line)
    {
        return line switch
        {
            MainMenuLine.StartGame => "PLAYER MODE",
            MainMenuLine.GameStyle => "GAME STYLE",
            MainMenuLine.Settings => "SETTINGS",
            MainMenuLine.DefineInputs => "DEFINE INPUTS",
            _ => "F10 - DEVELOPER TOOLS"
        };
    }

    /// <summary>Gets the words of a row's value, which LEFT and RIGHT change; nothing for a row that has no value.</summary>
    /// <param name="line">The row.</param>
    /// <param name="gameMode">The game shown on the PLAYER MODE row.</param>
    /// <param name="gameStyle">The game style chosen now.</param>
    /// <returns>The words, in characters the small font has, or an empty string.</returns>
    internal static string GetValue(MainMenuLine line, GameMode gameMode, GameStyle gameStyle)
    {
        if (line == MainMenuLine.StartGame)
            return GetGameModeName(gameMode);

        if (line == MainMenuLine.GameStyle)
            return GetGameStyleName(gameStyle);

        return string.Empty;
    }

    /// <summary>
    ///     Changes the value of the row the cursor is on, as LEFT (-1) and RIGHT (1) do on the GAME ADJUSTMENT page: the game
    ///     shown steps through those the game style has, wrapping at either end, and the game style switches whichever way it is pushed.
    ///     A row with no value does nothing. It is silent.
    /// </summary>
    /// <param name="step">-1 for LEFT, 1 for RIGHT.</param>
    internal void ChangeValue(int step)
    {
        if (Lines[Line] == MainMenuLine.StartGame)
        {
            var gameModes = PlayableGameModes.Get(_gameStateParams.GameSettings.GameStyle);
            _gameMode = gameModes[(gameModes.IndexOf(_gameMode) + step + gameModes.Length) % gameModes.Length];
            return;
        }

        if (Lines[Line] == MainMenuLine.GameStyle)
            SwitchGameStyle();
    }

    /// <summary>
    ///     Does what a row says: starts the game shown, switches the game style, or opens a page. It plays the select sound
    ///     first, for every row.
    /// </summary>
    /// <param name="line">The row.</param>
    /// <param name="gameStateManager">The screens, for a row that opens another.</param>
    /// <returns>True when the page has been left for another.</returns>
    internal bool Choose(MainMenuLine line, GameStateManager gameStateManager)
    {
        PlaySelectSound();
        Line = Array.IndexOf(Lines, line);
        switch (line)
        {
            case MainMenuLine.StartGame:
                gameStateManager.TransitionTo(PlayingState.CreateNewGame(_gameStateParams.ControlSettings,
                    _gameStateParams.GameSettings,
                    _gameMode, _textureSet, _gameStateParams.HighScorePages, _gameStateParams.Random));
                return true;

            case MainMenuLine.GameStyle:
                SwitchGameStyle();
                return false;

            case MainMenuLine.Settings:
                gameStateManager.TransitionTo(new SettingsState(_gameStateParams, _gameSettingsStore));
                return true;

            case MainMenuLine.DefineInputs:
                gameStateManager.TransitionTo(new DefineInputsState(_gameStateParams, new ControlSettingsStore()));
                return true;

            default:
                gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams, null, _gameSettingsStore));
                return true;
        }
    }

    /// <summary>Gets the row the cursor is on (test hook).</summary>
    internal MainMenuLine GetSelectedLine()
    {
        return Lines[Line];
    }

    /// <summary>Moves the cursor up (-1) or down (1) a row, wrapping at either end. It is silent.</summary>
    internal void MoveCursor(int step)
    {
        Line = (Line + step + Lines.Length) % Lines.Length;
    }

    /// <summary>Gets where a row's words are, in port pixels from the top of the screen.</summary>
    /// <param name="line">The row's place in the menu, counting from 0.</param>
    internal static int GetRowY(int line)
    {
        return FirstLineRow + line * LineStep;
    }

    /// <summary>Gets how much room the cursor takes at the left of the rows, with the gap after it, in port pixels.</summary>
    private static int GetCursorWidth()
    {
        return PlayerMenuCursor.Size.X + CursorGap;
    }

    /// <summary>Gets where a logo goes so that it is in the middle of the screen, at the port's sprite scale.</summary>
    /// <param name="texture">The logo, in arcade pixels.</param>
    /// <param name="y">The top of the logo, in port pixels from the top.</param>
    private static Rectangle GetCentredLogoBounds(Texture2D texture, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(texture.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(texture.Height);
        return new Rectangle((ScreenSize.Width - width) / 2, y, width, height);
    }

    /// <summary>Says whether a row has a value beside it, which LEFT and RIGHT change (see <see cref="GetValue" />).</summary>
    private static bool HasValue(MainMenuLine line)
    {
        return line is MainMenuLine.StartGame or MainMenuLine.GameStyle;
    }

    /// <summary>Plays the sound that tells the player an option has been selected (<see cref="SelectSoundNumber" />).</summary>
    private static void PlaySelectSound()
    {
        Sound.SendDirect(SelectSoundNumber);
    }

    /// <summary>Draws a line in the small font, in the middle of the screen.</summary>
    private void DrawCentredSmallText(SpriteBatch spriteBatch, string text, int y)
    {
        _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, GetCentredSmallTextColumn(text), y,
            TextPaletteIndex);
    }

    /// <summary>
    ///     Draws the title page's logo: the large title letters, "ROBOTRON:", forming up one after another as they do on
    ///     the title page, as a red body on a yellow rim, and then the "2084" mark below them in its own colours once the
    ///     last letter has settled.
    /// </summary>
    /// <remarks>
    ///     The letters' appear is made on the first draw, not when the page opens, because it reads the letters from the
    ///     mask's pixels, and a test opens the page with no textures.
    /// </remarks>
    private void DrawLogo(SpriteBatch spriteBatch)
    {
        var blitterDraw = _textureSet.BlitterDraw;
        _largeTitleLetterAppear ??= LargeTitleLetterAppear.CreateFromMasks(_textureSet.LargeTitleLettersRimTexture,
            _textureSet.LargeTitleLettersCoreTexture,
            GetCentredLogoBounds(_textureSet.LargeTitleLettersRimTexture, LargeTitleLettersRow).Location);
        _largeTitleLetterAppear.Draw(spriteBatch, blitterDraw, LargeTitleLettersRimColour, LargeTitleLettersCoreColour);
        if (!_largeTitleLetterAppear.IsFinished())
            return;

        blitterDraw.DrawSprite(spriteBatch, _textureSet.Title2084Texture,
            GetCentredLogoBounds(_textureSet.Title2084Texture, Logo2084Row), Color.White);
    }

    /// <summary>Gets where a line in the small font starts, so that it is in the middle of the screen.</summary>
    /// <param name="text">The line.</param>
    /// <returns>Where the line starts, in port pixels from the left.</returns>
    private int GetCentredSmallTextColumn(string text)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.ArcadeText.MeasureSmallText(text));
        return (ScreenSize.Width - width) / 2;
    }

    /// <summary>
    ///     Gets where the labels start, so that the menu is in the middle of the screen: from the cursor at its left to
    ///     whichever reaches furthest right, the longest value or the longest label of a row with no value.
    /// </summary>
    private int GetLabelColumn()
    {
        var widestLabel =
            ScreenSize.ToPortPixelsFromArcadePixels(Lines.Max(line =>
                _textureSet.ArcadeText.MeasureSmallText(GetLabel(line))));
        var valueRowsWidth = GetWidestValueRowLabelWidth() + ValueGap + GetWidestValueWidth();
        var width = GetCursorWidth() + Math.Max(widestLabel, valueRowsWidth);
        return (ScreenSize.Width - width) / 2 + GetCursorWidth();
    }

    /// <summary>Gets the width of the longest label of a row that has a value, in port pixels: the values start after it.</summary>
    private int GetWidestValueRowLabelWidth()
    {
        var widest = Lines.Where(HasValue).Max(line => _textureSet.ArcadeText.MeasureSmallText(GetLabel(line)));
        return ScreenSize.ToPortPixelsFromArcadePixels(widest);
    }

    /// <summary>Gets the width of the longest value any row can show, in port pixels.</summary>
    private int GetWidestValueWidth()
    {
        var gameModeNames = Enum.GetValues<GameMode>().Select(GetGameModeName);
        var gameStyleNames = new[] { GameStyle.Classic, GameStyle.Extended }.Select(GetGameStyleName);
        var widest = gameModeNames.Concat(gameStyleNames).Max(_textureSet.ArcadeText.MeasureSmallText);
        return ScreenSize.ToPortPixelsFromArcadePixels(widest);
    }

    /// <summary>
    ///     Moves the cursor on Up and Down, changes the value of its row on Left and Right, and does what its row says on
    ///     Enter or A.
    /// </summary>
    /// <param name="now">This tick's input.</param>
    /// <param name="gameStateManager">The screens, for a row that opens another.</param>
    /// <returns>True when the page has been left for another.</returns>
    private bool HandleCursorKeys(InputSnapshot now, GameStateManager gameStateManager)
    {
        if (WasPressed(now, Keys.Up, Buttons.DPadUp) || WasPressed(now, Keys.Up, Buttons.LeftThumbstickUp))
            MoveCursor(-1);

        if (WasPressed(now, Keys.Down, Buttons.DPadDown) || WasPressed(now, Keys.Down, Buttons.LeftThumbstickDown))
            MoveCursor(1);

        if (WasPressed(now, Keys.Left, Buttons.DPadLeft))
            ChangeValue(-1);

        if (WasPressed(now, Keys.Right, Buttons.DPadRight))
            ChangeValue(1);

        if (WasPressed(now, Keys.Enter, Buttons.A))
            return Choose(Lines[Line], gameStateManager);

        return false;
    }

    /// <summary>
    ///     Starts the game a function key names, if one went down: F1 a one player game, F2 a two player game in turn, F3 a
    ///     two
    ///     player game at once. A key for a game the game style does not have does nothing.
    /// </summary>
    /// <param name="now">This tick's input.</param>
    /// <param name="gameStateManager">The screens, for the game it starts.</param>
    /// <returns>True when the page has been left for another.</returns>
    private bool HandleShortcuts(InputSnapshot now, GameStateManager gameStateManager)
    {
        foreach (var (key, gameMode) in GameModeKeys)
        {
            if (!WasKeyPressed(now, key) || !PlayableGameModes.IsPlayable(_gameStateParams.GameSettings.GameStyle, gameMode))
                continue;

            _gameMode = gameMode;
            return Choose(MainMenuLine.StartGame, gameStateManager);
        }

        return false;
    }

    /// <summary>
    ///     Says whether any key, or any button on either controller, went down this tick, or a left stick was pushed up or
    ///     down, which moves the cursor.
    /// </summary>
    private bool IsAnyKeyOrButtonPressed(InputSnapshot now)
    {
        var isKeyPressed = now.KeyboardState.GetPressedKeys()
            .Any(key => !_previousSnapshot.KeyboardState.IsKeyDown(key));
        var isPadOnePressed = now.PlayerOneGamePadState.Buttons != _previousSnapshot.PlayerOneGamePadState.Buttons ||
                              now.PlayerOneGamePadState.DPad != _previousSnapshot.PlayerOneGamePadState.DPad;
        var isPadTwoPressed = now.PlayerTwoGamePadState.Buttons != _previousSnapshot.PlayerTwoGamePadState.Buttons ||
                              now.PlayerTwoGamePadState.DPad != _previousSnapshot.PlayerTwoGamePadState.DPad;
        return isKeyPressed || isPadOnePressed || isPadTwoPressed
               || WasStickPushed(now.PlayerOneGamePadState, _previousSnapshot.PlayerOneGamePadState)
               || WasStickPushed(now.PlayerTwoGamePadState, _previousSnapshot.PlayerTwoGamePadState);
    }

    /// <summary>
    ///     Says whether a controller's left stick has just been pushed up or down. MonoGame does not count that as a
    ///     button.
    /// </summary>
    /// <param name="now">The controller on this tick.</param>
    /// <param name="previous">The controller on the tick before.</param>
    internal static bool WasStickPushed(GamePadState now, GamePadState previous)
    {
        var isPushedUp = now.IsButtonDown(Buttons.LeftThumbstickUp) && !previous.IsButtonDown(Buttons.LeftThumbstickUp);
        var isPushedDown = now.IsButtonDown(Buttons.LeftThumbstickDown) &&
                           !previous.IsButtonDown(Buttons.LeftThumbstickDown);
        return isPushedUp || isPushedDown;
    }

    /// <summary>Gets the name of a game, as the PLAYER MODE row shows it.</summary>
    private static string GetGameModeName(GameMode gameMode)
    {
        return gameMode switch
        {
            GameMode.OnePlayer => "START ONE PLAYER GAME (F1)",
            GameMode.TwoPlayerAlternate => "START TWO PLAYER ALTERNATE (F2)",
            _ => "START TWO PLAYER SIMULTANEOUS (F3)"
        };
    }

    /// <summary>Gets the name of a game style, as the GAME STYLE row shows it.</summary>
    private static string GetGameStyleName(GameStyle gameStyle)
    {
        if (gameStyle == GameStyle.Extended)
            return "EXTENDED";

        return "CLASSIC";
    }

    /// <summary>
    ///     Switches between CLASSIC and EXTENDED, and saves the choice at once. When the new style does not have the game
    ///     shown on the PLAYER MODE row, the last one it does have is shown instead.
    /// </summary>
    private void SwitchGameStyle()
    {
        _gameStateParams.GameSettings.ToggleGameStyle();
        _gameSettingsStore.Save(_gameStateParams.GameSettings);
        _gameMode = PlayableGameModes.GetClosest(_gameStateParams.GameSettings.GameStyle, _gameMode);
    }

    /// <summary>True on the tick a key goes down.</summary>
    private bool WasKeyPressed(InputSnapshot now, Keys key)
    {
        return now.KeyboardState.IsKeyDown(key) && !_previousSnapshot.KeyboardState.IsKeyDown(key);
    }

    /// <summary>True on the tick a key, or a button on either controller, goes down.</summary>
    private bool WasPressed(InputSnapshot now, Keys key, Buttons button)
    {
        var isPadOnePressed = now.PlayerOneGamePadState.IsButtonDown(button) &&
                              !_previousSnapshot.PlayerOneGamePadState.IsButtonDown(button);
        var isPadTwoPressed = now.PlayerTwoGamePadState.IsButtonDown(button) &&
                              !_previousSnapshot.PlayerTwoGamePadState.IsButtonDown(button);
        return WasKeyPressed(now, key) || isPadOnePressed || isPadTwoPressed;
    }
}
