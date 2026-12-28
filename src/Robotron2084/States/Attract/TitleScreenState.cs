using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.Palette;
using Robotron2084.States.Attract.Models;
using Robotron2084.States.Menus;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.Attract;

/// <summary>
///     INTRO2 (notes §123): the arcade's Williams PRESENTATION page (notes §103; built by <c>LOGG2</c> in <c>RRLOG.ASM</c>, <c>$87A6</c> in the disassembly): the
///     "ROBOTRON:" large title letters and the "2084" mark over the operator's attract-mode welcome message
///     (<c>MESSER</c> and <c>LINOUT</c> in <c>RRLOG.ASM</c>, <c>$8822</c>-<c>$8836</c> in the disassembly, print two
///     25-character lines in the LARGE font, an empty row apart),
///     then the Vid Kidz / Williams credit strings in the SMALL font.
///     The big ROBOTRON letters come into view one after another, each pulled together from strips like an explosion run
///     backwards (<see cref="LargeTitleLetterAppear" />, notes §135), and the "2084" mark goes up once the last has settled.
///     COLOUR — the page's OWN decoded set (notes §106): the original writes seven colours into palette
///     entries 1-7 (<c>CSET</c> copying <c>LCTAB</c>, `$8A3A` and `$8A70` in the disassembly) and runs a WHITE flash
///     through them every three frames (<c>COL1</c>/<c>COLL</c>, `$8A4F`). The message and the page's credit strings are drawn in entry 6 (the
///     text operand `$66`), so they are ORANGE with a white sweep, and the
///     traced large title letters cycles through the same seven (notes §104). The ROM's OTHER attract page (the wall
///     + "ROBOTRON 2084" + "SAVE THE LAST HUMAN FAMILY", notes §94.1) is a different screen and is not
///     drawn here.
///     Port conventions kept on top: **1**, **2** or fire (the arcade's START 1 / START 2 buttons, ROM RRG23
///     START1/START2) open the menu page, where the game is chosen (F10 is the DEVELOPER TOOLS page's key, and is
///     live on every screen), and after
///     <see cref="AttractTuning.TitleIdleSeconds" /> of no start press the arcade's attract movie
///     takes over (notes §95/§96).
///     TEXT (notes §107): the page's two text panes alternate every
///     <see cref="AttractTuning.TitleArcadeTextSeconds" /> and <see cref="AttractTuning.TitlePortTextSeconds" /> — the
///     arcade's own lines (the welcome
///     message, with an empty row between its two lines as the arcade prints it, and the credit strings
///     in the SMALL font with the copyright an empty row below them in a colour of its own), then the
///     port's own (its two LARGE-font credit lines, on the arcade message's own rows). There is no
///     room for both at once, and the
///     port's lines are drawn in the page's text palette index so they flash orange and white like the arcade's.
/// </summary>
public sealed class TitleScreenState : IClosableGameState, IAttractState
{
    private const string CopyrightLine = "COPYRIGHT 1982 WILLIAMS ELECTRONICS INC.";

    /// <summary>
    ///     The copyright line's OWN colour. Palette index 2 is the page's own BLUE (`$C0`) — the
    ///     colour the ROM's string script writes for a credit line (`04 22` in front of "CREDITS: n" at
    ///     `$6D95`), which is the blue an arcade reference screenshot shows on that very line. It is
    ///     one of the seven entries the page writes, so it cycles with everything else: the white flash
    ///     sweeps through it, exactly as it sweeps through the orange above (notes §106).
    /// </summary>
    private const int CopyrightPaletteIndex = 2;

    private const int CopyrightRow = 197;

    /// <summary>
    ///     The port's own credit, which sits among these (notes §102.1). The
    ///     arcade's presentation page has no such line, so this one is a deliberate, labelled
    ///     addition — two LARGE-font lines, on the arcade pane's own message rows.
    /// </summary>
    private const string CreditLineOne = "REMAKE DEVELOPED BY";

    private const string CreditLineTwo = "SCOTT TUNSTALL";

    // Pane 2 — the port's own lines: its two LARGE-font credit lines (notes §102.1).
    // The credit's two lines sit on the arcade pane's message rows (LARGE font, an empty
    // row apart) so the panes swap in the same palette index.
    private const int CreditRowOne = WelcomeRowOne;

    private const int CreditRowTwo = WelcomeRowTwo;

    /// <summary>
    ///     The ROM's own credit strings under the message (notes §103): "DESIGNED BY VID KIDZ" and
    ///     "FOR WILLIAMS ELECTRONICS INC." are at ROM $6D85 (with a copy at $7F50 for the copyright).
    ///     The reference screen prints them in the SMALL font.
    /// </summary>
    private const string DesignedByLine = "ORIGINALLY DESIGNED BY VID KIDZ";

    private const int DesignedByRow = 172;

    private const string ForWilliamsLine = "FOR WILLIAMS ELECTRONICS INC.";

    private const int ForWilliamsRow = 182;

    // Layout of the presentation page (notes §103/§107), in arcade pixels on the arcade's screen (HudLayout.ArcadeScreen),
    // where the border of moving W logos is drawn. It sits inside that border, between the top row's bottom edge (arcade
    // row 42) and the bottom row's top edge (row 207). The large title letters are drawn at the port's sprite scale. The page's TEXT alternates between two
    // panes, swapping after TitleArcadeTextSeconds and TitlePortTextSeconds: there is no room for both at
    // once — and that is exactly what lets the arcade's two message lines have an EMPTY ROW between
    // them (the ROM prints them from cursors `$86` and `$96`, 16 rows apart on
    // an 8-row line grid, i.e. one blank line).
    private const int LargeTitleLettersRow = 46;

    private const int Logo2084Row = 88;

    /// <summary>The prompt that takes the copyright line's place now and then (port only).</summary>
    private const string MenuPromptLine = "PRESS ENTER FOR GAME MENU";

    /// <summary>
    ///     The palette entry the page's text is drawn in: the ROM's text colour operand (notes §106) —
    ///     <c>LINOUT</c>'s <c>LDA #$66</c> for the two welcome lines (`$884E` in the disassembly), and the same `$66` in front
    ///     of "DESIGNED BY VID KIDZ" in the string table <c>CPYM1</c> in <c>RRET.ASM</c> (`$6D75` in the disassembly). The page's own table makes entry 6 ORANGE, and the
    ///     page's white flash sweeps through it — so the text reads as "cycling
    ///     between orange and white". The port's OWN lines use it too, so the whole
    ///     page's text flashes together.
    /// </summary>
    private const int TextPaletteIndex = PresentationPagePalette.TextPaletteIndex;

    private const string WelcomeLineOne = "PRESENTED BY";
    private const string WelcomeLineTwo = "WILLIAMS ELECTRONICS INC.";

    // Pane 1 — the arcade's own lines: the welcome message (LARGE font), then the credit strings
    // (SMALL font) with the copyright on its own line below them. An empty 18-px row sits between
    // the two message lines, and an empty 16-px row between the credits and the copyright.
    private const int WelcomeRowOne = 137;

    private const int WelcomeRowTwo = 156;
    private readonly TimeSpan _arcadeTextDuration = TimeSpan.FromSeconds(AttractTuning.TitleArcadeTextSeconds);
    private readonly ButtonEdgeDetector _buttonEdgeDetector = new();
    private readonly GameStateParams _gameStateParams;
    private readonly TimeSpan _idleDuration = TimeSpan.FromSeconds(AttractTuning.TitleIdleSeconds);
    private readonly LargeTitleLetterAppear _largeTitleLetterAppear;

    /// <summary>
    ///     The pane the page HOLDS, or null to alternate the two as the attract cycle does (notes §107).
    /// </summary>
    private readonly TitleTextPane? _pinnedPane;

    private readonly IPlayerInputSource _playerInputSource;

    private readonly TimeSpan _portTextDuration = TimeSpan.FromSeconds(AttractTuning.TitlePortTextSeconds);
    private readonly PresentationPagePalette _presentationPagePalette = new();

    /// <summary>The snow behind and in front of the logos, or null out of season (port only, notes §169).</summary>
    private readonly Snowstorm? _snowstorm;

    private readonly TextureSet _textureSet;
    private readonly WilliamsLogoBorder _williamsLogoBorder;
    private TimeSpan _footerElapsed;
    private TimeSpan _idleElapsed;

    /// <summary>True while the ARCADE's text pane is up; it alternates with the port's (notes §107).</summary>
    private bool _isShowingArcadeText = true;

    /// <summary>True while the prompt, not the copyright line, is on the page's bottom row.</summary>
    private bool _isShowingMenuPrompt;

    private TimeSpan _textElapsed;

    /// <summary>
    ///     Opens the title page.
    /// </summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="pinnedPane">
    ///     The text pane to open on and hold (notes §107) — what the DEVELOPER TOOLS page's
    ///     TITLE PAGE 1 / TITLE PAGE 2 options pass. Null, the attract cycle's own, alternates the two.
    /// </param>
    public TitleScreenState(GameStateParams gameStateParams, TitleTextPane? pinnedPane = null)
    {
        _gameStateParams = gameStateParams;
        _pinnedPane = pinnedPane;
        _isShowingArcadeText = pinnedPane != TitleTextPane.Port;
        _playerInputSource = gameStateParams.PlayerInputSource;
        _textureSet = gameStateParams.TextureSet;
        if (XmasSeason.IsNow(gameStateParams.TimeProvider))
            _snowstorm = new Snowstorm(_textureSet.SnowflakeTexture, _textureSet.SmallSnowflakeTexture, gameStateParams.Random);

        _williamsLogoBorder = new WilliamsLogoBorder(SpriteMask.CreateFromTexture(_textureSet.WilliamsLogoTexture));
        _largeTitleLetterAppear = LargeTitleLetterAppear.CreateFromMasks(
            _textureSet.LargeTitleLettersRimTexture,
            _textureSet.LargeTitleLettersCoreTexture,
            new Point(
                (ScreenSize.Width - ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.LargeTitleLettersRimTexture.Width)) / 2,
                HudLayout.ToPortY(LargeTitleLettersRow)));

        // The presentation page runs its OWN decoded colour set (notes §106): entries 1-7 come
        // from the original's seven-byte table (LCTAB, $8A70 in the disassembly) with a white flash running through them every
        // 3 frames, and the message sits in entry 6. The message reads as "cycling between orange
        // and white", which is what this white flash does (notes §106).
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _presentationPagePalette.Start(palette);
    }

    /// <summary>Puts the palette entries the page's own colours took over back on the game's usual colours.</summary>
    public void Close()
    {
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            _presentationPagePalette.Stop(palette);
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _snowstorm?.DrawBehindLogos(spriteBatch, _textureSet.BlitterDraw);

        // The caller clears to black. This is the ROM's Williams PRESENTATION page (notes §103):
        // the border of 28 moving "W" logos, the logos, the operator's welcome message (two
        // 25-character lines) and the credit strings. The arcade's "CREDITS: n" line is not drawn,
        // because the port has no credits, and neither the playfield wall nor the score/lives belong to
        // this page: the cabinet's other attract page carries those.
        _williamsLogoBorder.Draw(spriteBatch, _textureSet.BlitterDraw);

        // The two logos, traced from an arcade screenshot (notes §103.4) — the R5 CPU
        // ROM we hold has no attract large title letters (§103.2). The large title letters' masks are drawn in the two
        // entries the page's large title letters cycle is on this step, so it colour-cycles through the page's own
        // seven COLOURS (§104/§106) — and it starts on the reference screenshot's own pair, a red
        // body on a yellow rim. The "2084" mark keeps its traced colours. Both at the port's 2x
        // sprite scale.
        var blitterDraw = _textureSet.BlitterDraw;
        _largeTitleLetterAppear.Draw(spriteBatch, blitterDraw,
            blitterDraw.GetPaletteIndexColour(_presentationPagePalette.GetLargeTitleLettersRimPaletteIndex()),
            blitterDraw.GetPaletteIndexColour(_presentationPagePalette.GetLargeTitleLettersPaletteIndex()));
        if (_largeTitleLetterAppear.IsFinished())
            DrawCentredLogo(spriteBatch, _textureSet.Title2084Texture, Logo2084Row);

        _snowstorm?.DrawInFrontOfLogos(spriteBatch, blitterDraw);

        // The page's text: ONE of its two panes, alternating (the arcade pane for TitleArcadeTextSeconds, the port's for TitlePortTextSeconds)
        // (notes §107). Both are drawn in the page's own text palette index — the ROM's operand `$66`, entry
        // 6, ORANGE with the white flash sweeping through it (notes §106) — so the port's credit
        // and the shortcut keys flash with the arcade's own lines.
        if (_isShowingArcadeText)
            DrawArcadeText(spriteBatch);
        else
            DrawPortText(spriteBatch);

        DrawFooter(spriteBatch);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        if (_textureSet.BlitterDraw.GamePalette is { } live)
            _presentationPagePalette.Update(live);

        AdvanceFooter(gameTime);

        _williamsLogoBorder.Tick();
        _largeTitleLetterAppear.Update();
        _snowstorm?.Update();

        var playerInputState = _playerInputSource.Poll();

        // START 1, START 2 or fire opens the menu page, where the game is chosen (port only: the arcade's START
        // buttons start a game themselves).
        if (_buttonEdgeDetector.Advance(playerInputState).AnyPressed())
        {
            gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
            return;
        }

        // Any button held means a human is at the machine — the arcade's
        // attract only runs while the cabinet sits idle.
        if (playerInputState.FireHeld || playerInputState.StartOnePlayerHeld || playerInputState.StartTwoPlayersHeld)
            _idleElapsed = TimeSpan.Zero;

        // Blink removed with the port's old prompt: the port's credit is not a prompt, and
        // flickering it every second made it hard to read (notes §101).

        AdvanceTextPane(gameTime);

        // The port's old "top ten" swap lived here; the arcade's table is its
        // own screen now (`HighScoreTableState`, notes §98) and the ROM's title
        // page (`FAMPAG`/`SPGSUB`) shows the title and nothing else.

        // Idle long enough: the machine starts playing itself (notes §94.3) — and
        // the arcade plays its STORY first: the ROM's FAMPAG/SPGSUB prints the
        // title, then the page script runs HISTO, whose DONE2 hands over to the
        // phony-player game (notes §95.1/§96).
        _idleElapsed += gameTime.ElapsedGameTime;
        if (_idleElapsed >= _idleDuration)
        {
            _idleElapsed = TimeSpan.Zero;
            gameStateManager.TransitionTo(new StorylineState(_gameStateParams));
        }
    }

    /// <summary>Gets which of the two text panes is up now.</summary>
    internal TitleTextPane GetShownPane()
    {
        if (_isShowingArcadeText)
            return TitleTextPane.Arcade;

        return TitleTextPane.Port;
    }

    /// <summary>Counts the bottom row's time, and swaps the copyright line and the prompt when it is up.</summary>
    private void AdvanceFooter(GameTime gameTime)
    {
        _footerElapsed += gameTime.ElapsedGameTime;
        if (_footerElapsed < TimeSpan.FromSeconds(AttractTuning.TitleFooterSeconds))
            return;

        _footerElapsed = TimeSpan.Zero;
        _isShowingMenuPrompt = !_isShowingMenuPrompt;
    }

    /// <summary>
    ///     Counts the time the text pane has been up, and swaps it for the other when its time is up (notes §107). A page
    ///     opened on a pane holds it.
    /// </summary>
    /// <param name="gameTime">The time for this tick.</param>
    private void AdvanceTextPane(GameTime gameTime)
    {
        if (_pinnedPane is not null)
            return;

        _textElapsed += gameTime.ElapsedGameTime;
        var textDuration = _portTextDuration;
        if (_isShowingArcadeText)
            textDuration = _arcadeTextDuration;

        if (_textElapsed < textDuration)
            return;

        _textElapsed = TimeSpan.Zero;
        _isShowingArcadeText = !_isShowingArcadeText;
    }

    /// <summary>
    ///     Pane 1 — the arcade's own lines: the operator's welcome message and the credit strings, all
    ///     in the page's text colour (the ROM's `$66` — notes §106) except the copyright, which gets an
    ///     entry of its own. The two message lines are ONE EMPTY ROW apart, as the arcade prints them,
    ///     and the copyright sits an empty row below the two credit lines.
    /// </summary>
    private void DrawArcadeText(SpriteBatch spriteBatch)
    {
        DrawCentredLargeText(spriteBatch, WelcomeLineOne, WelcomeRowOne, TextPaletteIndex);
        DrawCentredLargeText(spriteBatch, WelcomeLineTwo, WelcomeRowTwo, TextPaletteIndex);
        DrawCentredSmallText(spriteBatch, DesignedByLine, DesignedByRow, TextPaletteIndex);
        DrawCentredSmallText(spriteBatch, ForWilliamsLine, ForWilliamsRow, TextPaletteIndex);
    }

    /// <summary>Centres a large-font line horizontally and prints it in one palette index, on a black backing that keeps the snow off it.</summary>
    private void DrawCentredLargeText(SpriteBatch spriteBatch, string text, int y, int paletteIndex)
    {
        var x = GetCentredX(text, true);
        var portY = HudLayout.ToPortY(y);
        _textureSet.ArcadeText.DrawTextBacking(spriteBatch, x, ScreenSize.Width - x, portY, true);
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, x, portY, paletteIndex);
    }

    /// <summary>Centres one traced logo horizontally, at the port's 2x sprite scale.</summary>
    private void DrawCentredLogo(SpriteBatch spriteBatch, Texture2D texture, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(texture.Width);
        var height = ScreenSize.ToPortPixelsFromArcadePixels(texture.Height);
        var bounds = new Rectangle((ScreenSize.Width - width) / 2, HudLayout.ToPortY(y), width, height);
        _textureSet.BlitterDraw.DrawSprite(spriteBatch, texture, bounds, Color.White);
    }

    /// <summary>Centres a small-font line horizontally and prints it in one palette index, on a black backing that keeps the snow off it.</summary>
    private void DrawCentredSmallText(SpriteBatch spriteBatch, string text, int y, int paletteIndex)
    {
        var x = GetCentredX(text, false);
        var portY = HudLayout.ToPortY(y);
        _textureSet.ArcadeText.DrawTextBacking(spriteBatch, x, ScreenSize.Width - x, portY, false);
        _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, x, portY, paletteIndex);
    }

    /// <summary>
    ///     Draws the page's bottom row, under either pane: the copyright line, and now and then (every
    ///     <see cref="AttractTuning.TitleFooterSeconds" />) the prompt for the menu page in its place. The prompt is in
    ///     the copyright line's colour, so it cycles with it. Port only.
    /// </summary>
    private void DrawFooter(SpriteBatch spriteBatch)
    {
        if (_isShowingMenuPrompt)
        {
            DrawCentredSmallText(spriteBatch, MenuPromptLine, CopyrightRow, CopyrightPaletteIndex);
            return;
        }

        DrawCentredSmallText(spriteBatch, CopyrightLine, CopyrightRow, CopyrightPaletteIndex);
    }

    /// <summary>
    ///     Pane 2 — the port's own lines: its two LARGE-font credit lines (notes §102.1).
    ///     Port-only and labelled as such; they take the arcade pane's place in its message rows, and
    ///     the arcade's START buttons keep working exactly as they
    ///     did either way.
    /// </summary>
    private void DrawPortText(SpriteBatch spriteBatch)
    {
        DrawCentredLargeText(spriteBatch, CreditLineOne, CreditRowOne, TextPaletteIndex);
        DrawCentredLargeText(spriteBatch, CreditLineTwo, CreditRowTwo, TextPaletteIndex);
    }

    /// <summary>
    ///     The X that centres a line on the canvas, measured with the font's own glyph widths
    ///     (<see cref="ArcadeText.MeasureSmallText" />/<see cref="ArcadeText.MeasureLargeText" />) — the two
    ///     fonts advance differently, so a fixed per-character width would mis-centre one of them.
    /// </summary>
    private int GetCentredX(string text, bool isLarge)
    {
        var textWidth = _textureSet.ArcadeText.MeasureSmallText(text);
        if (isLarge)
            textWidth = _textureSet.ArcadeText.MeasureLargeText(text);

        var width = ScreenSize.ToPortPixelsFromArcadePixels(textWidth);
        return (ScreenSize.Width - width) / 2;
    }
}
