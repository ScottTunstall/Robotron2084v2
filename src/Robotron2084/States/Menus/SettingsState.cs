using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input.Extensions;
using Robotron2084.Input.Models;
using Robotron2084.Persistence;
using Robotron2084.States.Attract;
using Robotron2084.States.DeveloperTools;
using Robotron2084.States.Menus.Models;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.Menus;

/// <summary>
///     The GAME ADJUSTMENT page (notes §131) and its sub pages, GAME SETTINGS and SOUND SETTINGS — the cabinet's
///     service-mode settings, opened from the menu page or the DEVELOPER TOOLS page. F10 closes the GAME ADJUSTMENT
///     page to the DEVELOPER TOOLS page that leads to every service page, and closes a sub page back to GAME ADJUSTMENT.
///     Escape goes back to the page this one was opened from.
///     Each page is laid out as the arcade's own GAME ADJUSTMENT screen is: a left column of setting names with their
///     values in a second column, the page's own "->" cursor at the left of the line the cursor is on, and the
///     instructions under the list (notes §108) — WHITE for the heading, the instructions and the descriptive words,
///     GREEN for the settings themselves. What the rows are and what the keys do to them is decided by
///     <see cref="SettingsMenu" />.
///     Every change is written straight to <c>gameSettings.ini</c>, so the settings are there the next time the game
///     starts whatever happens next.
/// </summary>
public sealed class SettingsState : IClosableGameState, IMenuPage
{
    private const string ChangeLine = "LEFT RIGHT - CHANGE IT";
    private const string ChooseLine = "UP DOWN - SELECT A SETTING   ENTER - EDIT IT";

    // The cursor sits just left of the label column, exactly where the arcade's GAME ADJUSTMENT page
    // prints its cursor (column $0C), and it is that page's own cursor glyph — the small font's "->".
    private const int CursorColumn = 28;

    private const string ExitToDeveloperToolsLine = "ESC - BACK   F10 - DEVELOPER TOOLS";
    private const string ExitToGameAdjustmentLine = "ESC OR F10 - GAME ADJUSTMENT";
    private const int ExitRow = 171;
    private const int FirstLineRow = 38;

    /// <summary>It is one of the palette indices in <see cref="OwnedPaletteIndices" />.</summary>
    private const int HeadingPaletteIndex = 9;

    // The page's own colours (notes §108): headings, instructions and the words under each value in
    // the palette's WHITE ($FF, palette index 9), the settings' own text in its GREEN ($38, palette index 6). They are
    // the entries the arcade's page uses (its text colour $66 is palette index 6). No palette index can be assumed to
    // hold its CRTAB value — the page is opened from an attract screen, which leaves its own colours
    // up — so the page writes the two itself on entry (see OwnedPaletteIndices).
    /// <summary>It is one of the palette indices in <see cref="OwnedPaletteIndices" />.</summary>
    private const int InputPaletteIndex = 6;

    private const int InstructionsRow = 147;
    private const int LabelColumn = 37;
    private const int LineStep = 12;

    // The value column clears the longest label ("RESTORE FACTORY SETTINGS", 24 small-font glyphs
    // ≈ 120 arcade pixels from LabelColumn), and the descriptive word column clears the longest value. All the rows
    // and columns are arcade pixels on the page (PageLayout).
    private const int NoteColumn = 220;

    private const int SecondInstructionRow = 156;

    private const int TitleRow = 6;
    private const int ValueColumn = 170;
    private const string VolumeLine = "LEFT RIGHT - REDUCE OR INCREASE THE VOLUME";

    /// <summary>
    ///     The two entries this page draws with STATICALLY, written on entry. The selected line's label
    ///     sits in <see cref="DefineInputsHighlight.PaletteIndex" />, which that process itself puts on its GREEN
    ///     (notes §115). Palette indices 10-15 are left alone: the in-game animator owns those.
    /// </summary>
    private static readonly int[] OwnedPaletteIndices = [InputPaletteIndex, HeadingPaletteIndex];

    private readonly DefineInputsHighlight _defineInputsHighlight = new();
    private readonly GameSettings _gameSettings;
    private readonly GameSettingsStore _gameSettingsStore;
    private readonly GameStateParams _gameStateParams;
    private readonly HighScorePages _highScorePages;
    private readonly SettingsMenu _settingsMenu;
    private readonly TextureSet _textureSet;
    private InputSnapshot _previousSnapshot;

    /// <summary>Opens the GAME ADJUSTMENT page.</summary>
    public SettingsState(GameStateParams gameStateParams, GameSettingsStore gameSettingsStore)
        : this(gameStateParams, gameSettingsStore, new SettingsMenu())
    {
    }

    private SettingsState(GameStateParams gameStateParams, GameSettingsStore gameSettingsStore,
        SettingsMenu settingsMenu)
    {
        _settingsMenu = settingsMenu;
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _gameSettings = gameStateParams.GameSettings;
        _highScorePages = gameStateParams.HighScorePages;
        _gameSettingsStore = gameSettingsStore;
        _previousSnapshot = InputSnapshot.Read();
        RestorePalette();

        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _defineInputsHighlight.Start(palette);
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        DrawHeading(spriteBatch, GetTitle(), TitleRow);

        for (var line = 0; line < _settingsMenu.GetLineCount(); line++)
            DrawLine(spriteBatch, line, FirstLineRow + line * LineStep);

        DrawInstructions(spriteBatch);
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

        var now = InputSnapshot.Read();
        MoveOrChange(now);

        // Alt+Enter is the full-screen key, so Enter with Alt held edits nothing.
        if (WasPressed(now, Keys.Enter, Buttons.A) && !now.KeyboardState.IsAltHeld())
            Edit(gameStateManager);

        if (WasKeyPressed(now, Keys.F10))
            SaveAndLeavePage(gameStateManager);

        _previousSnapshot = now;
    }

    /// <summary>Makes the page again with the cursor on the same row. An action row that read YES reads NO again.</summary>
    public IMenuPage CreateReopened()
    {
        SettingsMenu settingsMenu = new(_settingsMenu.Page);
        settingsMenu.MoveTo(_settingsMenu.GetRow(_settingsMenu.Line));
        return new SettingsState(_gameStateParams, _gameSettingsStore, settingsMenu);
    }

    /// <inheritdoc />
    public MenuPageKind GetKind()
    {
        return _settingsMenu.Page switch
        {
            SettingsPage.GameSettings => MenuPageKind.GameSettings,
            SettingsPage.SoundSettings => MenuPageKind.SoundSettings,
            _ => MenuPageKind.GameAdjustment
        };
    }

    /// <summary>Moves the highlight on up and down, and changes the highlighted value on left and right.</summary>
    /// <param name="now">This tick's input.</param>
    private void MoveOrChange(InputSnapshot now)
    {
        if (WasPressed(now, Keys.Up, Buttons.DPadUp))
            _settingsMenu.MoveUp();

        if (WasPressed(now, Keys.Down, Buttons.DPadDown))
            _settingsMenu.MoveDown();

        if (WasPressed(now, Keys.Left, Buttons.DPadLeft))
            Change(-1);

        if (WasPressed(now, Keys.Right, Buttons.DPadRight))
            Change(1);
    }

    /// <summary>Edits the highlighted row and does what that asks for.</summary>
    private void Edit(GameStateManager gameStateManager)
    {
        switch (_settingsMenu.Edit(_gameSettings))
        {
            case SettingsAction.PreviewVolume:
                VolumePreview.Play(_settingsMenu.GetRow(_settingsMenu.Line), Random.Shared);
                break;

            case SettingsAction.OpenGameSettings:
                OpenPage(gameStateManager, new SettingsMenu(SettingsPage.GameSettings));
                break;

            case SettingsAction.OpenSoundSettings:
                OpenPage(gameStateManager, new SettingsMenu(SettingsPage.SoundSettings));
                break;

            case SettingsAction.SettingChanged:
            case SettingsAction.RestoreFactorySettings:
                _gameSettingsStore.Save(_gameSettings);
                break;

            case SettingsAction.ResetHighScores:
                foreach (var highScorePageParams in _highScorePages.All)
                    highScorePageParams.HighScoreStore.ResetToFactoryScores();
                break;
        }
    }

    /// <summary>
    ///     Saves, then leaves the page: a sub page goes back to GAME ADJUSTMENT, with the cursor on the line that opened
    ///     it, and GAME ADJUSTMENT goes to DEVELOPER TOOLS.
    /// </summary>
    private void SaveAndLeavePage(GameStateManager gameStateManager)
    {
        _gameSettingsStore.Save(_gameSettings);
        if (_settingsMenu.Page == SettingsPage.GameAdjustment)
        {
            gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams, null, _gameSettingsStore));
            return;
        }

        var linkRow = SettingsRow.SoundSettingsPage;
        if (_settingsMenu.Page == SettingsPage.GameSettings)
            linkRow = SettingsRow.GameSettingsPage;

        SettingsMenu gameAdjustmentMenu = new();
        gameAdjustmentMenu.MoveTo(linkRow);
        OpenPage(gameStateManager, gameAdjustmentMenu);
    }

    private void OpenPage(GameStateManager gameStateManager, SettingsMenu settingsMenu)
    {
        gameStateManager.TransitionTo(new SettingsState(_gameStateParams, _gameSettingsStore, settingsMenu));
    }

    private string GetTitle()
    {
        return _settingsMenu.Page switch
        {
            SettingsPage.GameSettings => "GAME SETTINGS",
            SettingsPage.SoundSettings => "SOUND SETTINGS",
            _ => "GAME ADJUSTMENT"
        };
    }

    /// <summary>The page's instruction lines: what the keys do on this page, and where F10 goes.</summary>
    private void DrawInstructions(SpriteBatch spriteBatch)
    {
        var isSoundPage = _settingsMenu.Page == SettingsPage.SoundSettings;
        DrawInstruction(spriteBatch, ChooseLine, InstructionsRow);
        DrawInstruction(spriteBatch, isSoundPage ? VolumeLine : ChangeLine, SecondInstructionRow);

        var isGameAdjustmentPage = _settingsMenu.Page == SettingsPage.GameAdjustment;
        DrawInstruction(spriteBatch, isGameAdjustmentPage ? ExitToDeveloperToolsLine : ExitToGameAdjustmentLine,
            ExitRow);
    }

    /// <summary>
    ///     Steps the highlighted row, writing the change straight to the file. A change to a volume plays its sample at the
    ///     new volume.
    /// </summary>
    private void Change(int direction)
    {
        var row = _settingsMenu.GetRow(_settingsMenu.Line);
        var valueBefore = _settingsMenu.GetValue(_gameSettings, row);
        _settingsMenu.Change(_gameSettings, direction);
        _gameSettingsStore.Save(_gameSettings);

        if (SettingsMenu.IsVolumeRow(row) && _settingsMenu.GetValue(_gameSettings, row) != valueBefore)
            VolumePreview.Play(row, Random.Shared);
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
    ///     One line: the arcade's "->" if the cursor is on it, then its label and its value, then the
    ///     descriptive word (or the action row's prompt). The selected line's label is the page's one
    ///     cycling thing (notes §115); the value and the word stay on the page's static colours.
    /// </summary>
    private void DrawLine(SpriteBatch spriteBatch, int line, int y)
    {
        var labelPaletteIndex = InputPaletteIndex;
        if (_settingsMenu.Line == line)
        {
            DrawCursor(spriteBatch, y);
            labelPaletteIndex = DefineInputsHighlight.PaletteIndex;
        }

        var row = _settingsMenu.GetRow(line);
        DrawText(spriteBatch, SettingsMenu.GetLabel(row), PageLayout.ToPortX(LabelColumn), y, labelPaletteIndex);

        var value = _settingsMenu.GetValue(_gameSettings, row);
        if (value.Length > 0)
            DrawText(spriteBatch, value, PageLayout.ToPortX(ValueColumn), y, InputPaletteIndex);

        string note;
        if (SettingsMenu.IsActionRow(row))
            note = _settingsMenu.GetActionHint(row);
        else
            note = SettingsMenu.GetNote(_gameSettings, row);

        if (note.Length > 0)
            DrawText(spriteBatch, note, PageLayout.ToPortX(NoteColumn), y, HeadingPaletteIndex);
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

    private bool WasKeyPressed(InputSnapshot now, Keys key)
    {
        return now.KeyboardState.IsKeyDown(key) && !_previousSnapshot.KeyboardState.IsKeyDown(key);
    }

    private bool WasPadPressed(InputSnapshot now, Buttons button)
    {
        return (now.PlayerOneGamePadState.IsButtonDown(button) &&
                !_previousSnapshot.PlayerOneGamePadState.IsButtonDown(button))
               || (now.PlayerTwoGamePadState.IsButtonDown(button) &&
                   !_previousSnapshot.PlayerTwoGamePadState.IsButtonDown(button));
    }

    /// <summary>True on the tick the key or the pad button (either pad) goes down.</summary>
    private bool WasPressed(InputSnapshot now, Keys key, Buttons button)
    {
        return WasKeyPressed(now, key) || WasPadPressed(now, button);
    }
}
