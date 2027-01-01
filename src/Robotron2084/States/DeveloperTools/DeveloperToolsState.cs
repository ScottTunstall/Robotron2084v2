using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.Persistence;
using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.States.Attract.Models;
using Robotron2084.States.Menus;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop;
using Robotron2084.States.SpriteTest;
using Robotron2084.Tuning;

namespace Robotron2084.States.DeveloperTools;

/// <summary>
///     The DEVELOPER TOOLS page — port-only, and the one page F10 opens from EVERY screen (notes §101).
///     Its LOOK is the arcade's service pages' (notes §108), the same as the GAME ADJUSTMENT and DEFINE
///     INPUTS pages: a centred heading in the LARGE font, the list of options in the SMALL font with the
///     arcade's own "->" cursor at the left of the line the cursor is on, and the instructions under the
///     list. WHITE for the heading, the instructions and the exit line, GREEN for the options, and the
///     highlighted option strobing in the page's own cycling palette index (notes §115) exactly as the selected
///     line does on those two pages.
///     The options jump straight to the NOT AI SLOP screen that the program starts on (notes §183), then to the MAIN MENU
///     page, then to the screens the attract cycle passes through in the order
///     the cycle
///     shows them: the title page on its arcade pane (the ROBOTRON 2084 presentation page as the cabinet
///     prints it), the title page on the pane that carries the port's credit, the STORY movie, the
///     machine playing itself (the CLASSIC demo with one player, and the EXTENDED one with two together), the CLASSIC and the EXTENDED HIGH SCORE tables (each on its own, then the title page), the
///     EXTENDED table as it celebrates a new high score, with its fireworks,
///     the DEFINE INPUTS page, the GAME ADJUSTMENT
///     page with the gameplay settings (notes §131), the SPRITE TEST page, the SOUND TEST page and the GORF, BERZERK and
///     GENERAL SPEECH TEST pages (notes §149). The lines after the tenth have no number keys.
///     The list is longer than the page has room for, so it scrolls to keep the cursor in sight, and a line under it says so.
///     Keys: Up/Down (or the stick) moves the cursor, Enter (or A) chooses, and 1 to 9, then 0, choose a line
///     directly. F10 (or B) closes the page — back to the title, the one attract screen this page's options
///     do not already reach — which is why the shell's F10 switch leaves this page to the page itself.
///     Escape goes back to the page this one was opened from, and from a screen opened here it comes back here.
/// </summary>
public sealed class DeveloperToolsState : IClosableGameState, IMenuPage
{
    private const string ChooseLine = "UP DOWN - SELECT AN OPTION   ENTER OR JOYPAD A - CHOOSE IT";

    // The cursor sits just left of the label column, exactly where the arcade's GAME ADJUSTMENT page
    // prints its cursor (column $0C), and it is that page's own cursor glyph — the small font's "->".
    private const int CursorColumn = 28;

    private const string DirectLine = "1 TO 9 AND 0 - CHOOSE AN OPTION DIRECTLY";
    private const string ExitLine = "ESC - BACK   F10 OR JOYPAD B - CLOSE THIS PAGE";

    /// <summary>How far the exit line is below the first instruction line, in arcade pixels.</summary>
    private const int ExitLineOffset = 24;

    private const int FirstLineRow = 23;

    /// <summary>It is one of the palette indices in <see cref="OwnedPaletteIndices" />.</summary>
    private const int HeadingPaletteIndex = 9;

    /// <summary>How far the first instruction line is below the line that says the list scrolls, in arcade pixels.</summary>
    private const int InstructionsOffset = 9;

    private const int LabelColumn = 37;

    private const int LineStep = 9;

    /// <summary>How many options the list shows at once.</summary>
    private const int MostOptionsShown = 15;

    // The page's own colours (notes §108) are the GAME ADJUSTMENT page's: WHITE (palette index 9) for the
    // heading, the instructions and the exit line, GREEN (palette index 6) for the options themselves. No palette index
    // can be assumed to hold its CRTAB value — the page opens from any screen, and the screen it came
    // from may have left them holding anything — so the page writes the two itself on entry.
    /// <summary>It is one of the palette indices in <see cref="OwnedPaletteIndices" />.</summary>
    private const int OptionPaletteIndex = 6;

    private const string ScrollLine = "USE CURSOR KEYS TO SCROLL";

    /// <summary>
    ///     How far the line that says the list scrolls is below the row an option after the last one shown would take, in arcade
    ///     pixels.
    /// </summary>
    private const int ScrollLineOffset = 1;

    /// <summary>How far the second instruction line is below the first, in arcade pixels.</summary>
    private const int SecondInstructionOffset = 9;

    private const string Title = "DEVELOPER TOOLS";
    private const int TitleRow = 6;

    /// <summary>
    ///     The number keys that choose a line directly, in list order: 1 to 9, then 0 for the tenth. A line after the
    ///     tenth has none.
    /// </summary>
    private static readonly Keys[] DirectKeys =
    [
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0
    ];

    /// <summary>
    ///     The page's options in list order: the NOT AI SLOP screen that the program starts on (notes §183), then the
    ///     MAIN MENU page, then the attract cycle's own screens in the order the cycle
    ///     shows them (notes §94/§95), then the two service pages — the port's control definitions
    ///     and the arcade's GAME ADJUSTMENT settings (notes §131) — then the SPRITE TEST page, the SOUND TEST page and the
    ///     GORF, BERZERK and GENERAL
    ///     SPEECH TEST pages (notes §149).
    /// </summary>
    private static readonly string[] Options =
    [
        "NOT AI SLOP",
        "MAIN MENU",
        "TITLE PAGE 1",
        "TITLE PAGE 2",
        "STORY",
        "DEMO (SINGLE PLAYER CLASSIC)",
        "DEMO (TWO PLAYER SIMULTANEOUS, EXTENDED)",
        "HIGH SCORE (CLASSIC)",
        "HIGH SCORE (EXTENDED)",
        "HIGH SCORE (FIREWORKS)",
        "DEFINE INPUTS",
        "GAME ADJUSTMENT",
        "SPRITE TEST",
        "SOUND TEST",
        "GORF SPEECH TEST",
        "BERZERK SPEECH TEST",
        "GENERAL SPEECH TEST"
    ];

    /// <summary>
    ///     The two entries this page draws with STATICALLY, written on entry. The highlighted option's
    ///     label sits in <see cref="DefineInputsHighlight.PaletteIndex" />, which that process itself puts on
    ///     its GREEN (notes §115). Palette indices 10-15 are left alone: the in-game animator owns those.
    /// </summary>
    private static readonly int[] OwnedPaletteIndices = [OptionPaletteIndex, HeadingPaletteIndex];

    private readonly ControlSettingsStore _controlSettingsStore;
    private readonly DefineInputsHighlight _defineInputsHighlight = new();
    private readonly GameSettingsStore _gameSettingsStore;
    private readonly GameStateParams _gameStateParams;
    private readonly TextureSet _textureSet;

    private InputSnapshot _previousSnapshot;

    /// <summary>
    ///     Opens the page, and stops every sound and all the speech at once, with anything waiting to be played or said.
    /// </summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="controlSettingsStore">
    ///     The store the DEFINE INPUTS option hands to the definitions page itself. The shell passes its own;
    ///     a page opened from outside the shell (the sound test, the settings page) takes the default.
    /// </param>
    /// <param name="gameSettingsStore">
    ///     The store the GAME ADJUSTMENT option hands to that page (notes §131), on the same
    ///     terms as <paramref name="controlSettingsStore" />.
    /// </param>
    public DeveloperToolsState(GameStateParams gameStateParams, ControlSettingsStore? controlSettingsStore = null,
        GameSettingsStore? gameSettingsStore = null)
    {
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _controlSettingsStore = controlSettingsStore ?? new ControlSettingsStore();
        _gameSettingsStore = gameSettingsStore ?? new GameSettingsStore();
        _previousSnapshot = InputSnapshot.Read();
        RestorePalette();
        Sound.StopRobotronSounds();
        Speech.Stop();

        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Start(palette);
    }

    /// <summary>The option the cursor is on.</summary>
    internal int Line { get; private set; }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        DrawHeading(spriteBatch, Title, TitleRow);

        var firstLineShown = GetFirstLineShown();
        for (var shownIndex = 0; shownIndex < MostOptionsShown; shownIndex++)
            DrawOption(spriteBatch, firstLineShown + shownIndex, GetOptionRow(shownIndex));

        DrawInstruction(spriteBatch, ScrollLine, GetScrollLineRow());
        var instructionsRow = GetInstructionsRow();
        DrawInstruction(spriteBatch, ChooseLine, instructionsRow);
        DrawInstruction(spriteBatch, DirectLine, instructionsRow + SecondInstructionOffset);
        DrawInstruction(spriteBatch, ExitLine, GetExitRow());
    }

    /// <summary>Puts the palette index the highlight used back on the game's usual colour when the page is left.</summary>
    public void Close()
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            DefineInputsHighlight.Stop(palette);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Update(palette);

        HandleInput(InputSnapshot.Read(), gameStateManager);
    }

    /// <inheritdoc />
    public IMenuPage CreateReopened()
    {
        return new DeveloperToolsState(_gameStateParams, _controlSettingsStore, _gameSettingsStore) { Line = Line };
    }

    /// <inheritdoc />
    public MenuPageKind GetKind()
    {
        return MenuPageKind.DeveloperTools;
    }

    /// <summary>Moves the cursor, opens a screen or closes the page, as this tick's input asks.</summary>
    /// <param name="now">This tick's input.</param>
    /// <param name="gameStateManager">The screens.</param>
    internal void HandleInput(InputSnapshot now, GameStateManager gameStateManager)
    {
        var presses = new InputPresses(now, _previousSnapshot);
        _previousSnapshot = now;

        if (presses.WasPressed(Keys.Up, Buttons.DPadUp, Buttons.LeftThumbstickUp))
            Line = Move(Line, -1);

        if (presses.WasPressed(Keys.Down, Buttons.DPadDown, Buttons.LeftThumbstickDown))
            Line = Move(Line, 1);

        var chosen = presses.WasPressed(Keys.Enter, Buttons.A);
        if (GetLineOfPressedKey(presses) is { } lineOfKey)
        {
            Line = lineOfKey;
            chosen = true;
        }

        if (WasClosePressed(presses))
        {
            gameStateManager.TransitionTo(new TitleScreenState(_gameStateParams));
            return;
        }

        if (chosen)
            Choose(Line, gameStateManager);
    }

    /// <summary>Where the exit line is drawn, in arcade pixels down the page (test hook).</summary>
    internal static int GetExitRow()
    {
        return GetInstructionsRow() + ExitLineOffset;
    }

    /// <summary>Where the first instruction line is drawn, in arcade pixels down the page (test hook).</summary>
    internal static int GetInstructionsRow()
    {
        return GetScrollLineRow() + InstructionsOffset;
    }

    /// <summary>Where the line that says the list scrolls is drawn, in arcade pixels down the page: just under the list (test hook).</summary>
    internal static int GetScrollLineRow()
    {
        return GetOptionRow(MostOptionsShown) + ScrollLineOffset;
    }

    /// <summary>How many options the page has, shown or not (test hook).</summary>
    internal static int GetOptionCount()
    {
        return Options.Length;
    }

    /// <summary>How many options the page shows at once (test hook).</summary>
    internal static int GetShownOptionCount()
    {
        return MostOptionsShown;
    }

    /// <summary>Where an option's line is drawn, in arcade pixels down the page (test hook).</summary>
    /// <param name="shownIndex">The option's place among the ones shown, counting from 0.</param>
    internal static int GetOptionRow(int shownIndex)
    {
        return FirstLineRow + (shownIndex * LineStep);
    }

    /// <summary>
    ///     Gets the option at the top of the part of the list that is shown (test hook). The cursor is in the middle of that part,
    ///     except near either end of the list.
    /// </summary>
    /// <returns>The option's place in the list, counting from 0.</returns>
    internal int GetFirstLineShown()
    {
        return Math.Clamp(Line - (MostOptionsShown / 2), 0, Options.Length - MostOptionsShown);
    }

    /// <summary>Says whether the page was closed: F10, or a controller's B button.</summary>
    /// <param name="presses">What went down this tick.</param>
    internal static bool WasClosePressed(InputPresses presses)
    {
        return presses.WasPressed(Keys.F10, Buttons.B);
    }

    /// <summary>Makes the screen an option opens.</summary>
    /// <param name="line">The option's place in <see cref="Options" />.</param>
    /// <returns>The screen.</returns>
    internal IGameState CreateScreen(int line)
    {
        Func<IGameState>[] screenMakers =
        [
            // Port only: the screen the program starts on, which goes on to the title page.
            () => new NotAiSlopState(_gameStateParams, () => new TitleScreenState(_gameStateParams)),
            // Port only: the page where a game is started, the game style chosen and the settings opened.
            () => new MainMenuState(_gameStateParams, _gameSettingsStore),
            // The title page as the cabinet prints it: its own pane, held open (notes §107).
            () => new TitleScreenState(_gameStateParams, TitleTextPane.Arcade),
            // The title page on the pane that carries the port's credit.
            () => new TitleScreenState(_gameStateParams, TitleTextPane.Port),
            () => new StorylineState(_gameStateParams),
            // Each demo is asked for by name, so the attract cycle's turns are left as they were (notes §187).
            () => new AttractState(_gameStateParams, _gameStateParams.DemoGameFactory.CreateClassicOnePlayer()),
            // Port only: the EXTENDED demo.
            () => new AttractState(_gameStateParams, _gameStateParams.DemoGameFactory.CreateExtendedTwoPlayerSimultaneous()),
            () => CreateHighScoreTable(GameStyle.Classic),
            () => CreateHighScoreTable(GameStyle.Extended),
            // Port only: the EXTENDED table as it comes up after a game that put a score into it.
            () => CreateHighScoreTable(GameStyle.Extended, true),
            () => new DefineInputsState(_gameStateParams, _controlSettingsStore),
            // The arcade's service-mode settings: the gameplay adjustments (notes §131).
            () => new SettingsState(_gameStateParams, _gameSettingsStore),
            // Port only: every sprite, animating as it does in the game.
            () => new SpriteTestState(_gameStateParams),
            () => new SoundTestState(_gameStateParams),
            // Port only: the Gorf speech lines, one at a time (notes §149).
            () => new SpeechTestState(_gameStateParams, SpeechFolders.Gorf),
            // Port only: the Berzerk robot's speech lines, one at a time.
            () => new SpeechTestState(_gameStateParams, SpeechFolders.Berzerk),
            // Port only: the game's own speech lines, one at a time.
            () => new SpeechTestState(_gameStateParams, SpeechFolders.Game)
        ];
        return screenMakers[line]();
    }

    /// <summary>Gets the option whose own key went down this tick. When several did, it is the lowest on the page.</summary>
    /// <param name="presses">What went down this tick.</param>
    /// <returns>The option's place in the list, or null when none of the keys did.</returns>
    private static int? GetLineOfPressedKey(InputPresses presses)
    {
        for (var line = DirectKeys.Length - 1; line >= 0; line--)
        {
            if (presses.WasKeyPressed(DirectKeys[line]))
                return line;
        }

        return null;
    }

    /// <summary>Moves the cursor, wrapping at either end of the list.</summary>
    private static int Move(int line, int step)
    {
        var count = Options.Length;
        return (line % count + count + step) % count;
    }

    /// <summary>Leaves the page for the screen the highlighted option names.</summary>
    private void Choose(int line, GameStateManager gameStateManager)
    {
        gameStateManager.OpenFromPage(this, CreateScreen(line));
    }

    /// <summary>Makes one game style's high score table page on its own, which hands on to the title page.</summary>
    /// <param name="gameStyle">The game style whose table is shown.</param>
    /// <param name="isCelebrating">
    ///     True to show the page as it celebrates a new high score, with whatever its style shows behind it then.
    /// </param>
    private HighScoreTableState CreateHighScoreTable(GameStyle gameStyle, bool isCelebrating = false)
    {
        return new HighScoreTableState(_gameStateParams, _gameStateParams.HighScorePages.Get(gameStyle),
            () => new TitleScreenState(_gameStateParams), isCelebrating: isCelebrating);
    }

    /// <summary>
    ///     The cursor on the selected line: the arcade's own — the GAME ADJUSTMENT page prints the small
    ///     font's "->" glyph at column $0C on the row the move lever is on, in palette entry 9.
    /// </summary>
    private void DrawCursor(SpriteBatch spriteBatch, int y)
    {
        _textureSet.BlitterDraw.DrawGlyphStatic(spriteBatch, _textureSet.CursorArrowTexture, PageLayout.ToPortX(CursorColumn),
            PageLayout.ToPortY(y), HeadingPaletteIndex);
    }

    /// <summary>The heading: the arcade's LARGE font, centred, in the page's WHITE.</summary>
    private void DrawHeading(SpriteBatch spriteBatch, string text, int y)
    {
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, GetCentredX(text, true), PageLayout.ToPortY(y), HeadingPaletteIndex);
    }

    /// <summary>An instruction line under the list: the SMALL font, centred, in the page's WHITE.</summary>
    private void DrawInstruction(SpriteBatch spriteBatch, string text, int y)
    {
        DrawText(spriteBatch, text, GetCentredX(text), y, HeadingPaletteIndex);
    }

    /// <summary>
    ///     One option: the arcade's "->" if the cursor is on it, then its words. The highlighted option
    ///     is the page's one cycling thing (notes §115); the rest stay on the page's static GREEN.
    /// </summary>
    private void DrawOption(SpriteBatch spriteBatch, int line, int y)
    {
        if (Line == line)
            DrawCursor(spriteBatch, y);

        var paletteIndex = OptionPaletteIndex;
        if (Line == line)
            paletteIndex = DefineInputsHighlight.PaletteIndex;

        DrawText(spriteBatch, Options[line], PageLayout.ToPortX(LabelColumn), y, paletteIndex);
    }

    /// <summary>A line of the small font at a column on the screen, in port pixels, and a row on the page, in arcade pixels.</summary>
    private void DrawText(SpriteBatch spriteBatch, string text, int x, int y, int paletteIndex)
    {
        _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, x, PageLayout.ToPortY(y), paletteIndex);
    }

    /// <summary>The X that centres a line of the given font on the canvas.</summary>
    private int GetCentredX(string text, bool isLarge = false)
    {
        var textWidth = _textureSet.ArcadeText.MeasureSmallText(text);
        if (isLarge)
            textWidth = _textureSet.ArcadeText.MeasureLargeText(text);

        var width = ScreenSize.ToPortPixelsFromArcadePixels(textWidth);
        return (ScreenSize.Width - width) / 2;
    }

    /// <summary>
    ///     Puts this page's two entries back on their CRTAB values (notes §108). They are what the page
    ///     draws with, and the screen it came from may have left them holding anything at all.
    /// </summary>
    private void RestorePalette()
    {
        if (_textureSet.BlitterDraw.GamePalette is not { } palette)
            return;

        palette.ResetToDefault(OwnedPaletteIndices);
    }
}
