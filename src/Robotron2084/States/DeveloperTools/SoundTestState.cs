using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.States.DeveloperTools.Models;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.DeveloperTools;

/// <summary>
///     The SOUND TEST page (opened from the DEVELOPER TOOLS page, and closed with F10 back to the DEVELOPER
///     TOOLS page): the arcade's own sound test
///     with every sound the board has, each named as the sound ROM's source names it.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRTEST2.ASM</c>, routines <c>SNDSRT</c> and <c>SNDCYC</c> ("SOUND TEST"), called from
///             <c>RRTEST1.ASM</c> (<c>DIAG6</c>); the sounds' names are from <c>VSNDRM3.SRC</c>.
///         </item>
///         <item>Disassembly: <c>SOUND_TEST</c> (<c>$F5A7</c>) and the routines at <c>$FC90</c> to <c>$FCE5</c>.</item>
///     </list>
///     The arcade clears the screen and prints "SOUND LINE" and a number in the large font, in the game's white,
///     and plays one sound; the service switch ADVANCE moves on to the next (and past the last, back to the first),
///     and the AUTO UP switch makes it move on by itself. Left alone, a sound is started again every 64 vblanks (the port
///     waits until the sound has finished, so a long one is not cut off)
///     (<c>LDA #$40</c>, <c>STA PD+4,U</c>), after the board has been silenced and given a vblank to settle
///     (sound lines high, <c>$2C</c>, high again). The arcade steps through the six sound lines, so it only
///     reaches the numbers 1, 2, 4, 8, 16 and 32; this page steps through all 63, which is the one difference.
///     After the 63 comes one entry that is not a single sound: the transporter, the sound of a brain wave's robots
///     being beamed in (<c>RRT2.ASM</c> <c>TRSPRC</c>), which the main board makes by sending sound <c>$12</c> over and
///     over.
///     The port's controls are in <see cref="ListenPageControls" />.
///     The fonts have no <c>$</c>, so it is shown as <c>S</c>; apostrophes and <c>#</c> in the source's words are left
///     out.
/// </remarks>
public sealed class SoundTestState : IGameState
{
    private const int DescriptionRow = 85;

    private const int ExitRow = 171;

    private const int InstructionsRow = 138;

    private const int NameRow = 60;

    private const int NumberRow = 35;

    private const int PositionRow = 100;

    /// <summary>
    ///     The ticks the board must have been finished for before the sound is started again: the audio already queued
    ///     for the speakers is still playing out.
    /// </summary>
    private const int QuietTicksNeeded = 6;

    /// <summary>The vblanks a sound is left alone before it is started again (<c>LDA #$40</c>).</summary>
    private const int RepeatTicks = 0x40;

    private const int SecondInstructionRow = 147;

    private const int ThirdInstructionRow = 156;

    /// <summary>
    ///     The vblanks the board is given to settle between stopping it and sending the number (<c>NAP 1</c> three
    ///     times).
    /// </summary>
    private const int SettleTicks = 3;

    /// <summary>
    ///     The sound number that silences the board (<c>BGEND</c>, the arcade's <c>$2C</c> sent through the inverting
    ///     pins).
    /// </summary>
    private const int SilenceNumber = 0x13;

    /// <summary>
    ///     The palette index the page draws in: the game's white (the page's own heading colour in the other service
    ///     pages).
    /// </summary>
    private const int TextPaletteIndex = 9;

    /// <summary>
    ///     The page's list: the board's 63 sounds in sound-number order, then the transporter.
    /// </summary>
    private static readonly IReadOnlyList<SoundTestEntry> Entries =
    [
        .. BoardSounds.All.Select(boardSound => new SoundTestEntry(
            "SOUND " + boardSound.Number.ToString("X2", CultureInfo.InvariantCulture), boardSound.Name, boardSound.Description,
            boardSound.Number)),
        new("TRANSPORTER", "TRSPRC", "BRAIN WAVE", null)
    ];

    private readonly GameStateParams _gameStateParams;
    private readonly TextureSet _textureSet;
    private int _index;
    private bool _isAutoUp;
    private InputSnapshot _previousSnapshot;
    private int _quietTicks;
    private int _repeatTicksLeft;
    private int _settleTicksLeft;

    /// <summary>Opens the page and starts the first sound.</summary>
    /// <param name="gameStateParams">The attract sequence's shared services.</param>
    public SoundTestState(GameStateParams gameStateParams)
    {
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _previousSnapshot = InputSnapshot.Read();
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            palette.ResetToDefault(TextPaletteIndex);

        StartSound();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        var soundTestEntry = GetCurrentSoundTestEntry();
        DrawLarge(spriteBatch, soundTestEntry.Heading, NumberRow);
        DrawLarge(spriteBatch, ToDisplay(soundTestEntry.Name), NameRow);
        DrawSmall(spriteBatch, ToDisplay(soundTestEntry.Description), DescriptionRow);
        var autoUpWord = "OFF";
        if (_isAutoUp)
            autoUpWord = "ON";

        DrawSmall(spriteBatch, $"{_index + 1} OF {Entries.Count}   AUTO UP {autoUpWord}", PositionRow);
        DrawSmall(spriteBatch, ListenPageControls.AdvanceLine, InstructionsRow);
        DrawSmall(spriteBatch, ListenPageControls.AutoLine, SecondInstructionRow);
        DrawSmall(spriteBatch, ListenPageControls.JoypadLine, ThirdInstructionRow);
        DrawSmall(spriteBatch, ListenPageControls.ExitLine, ExitRow);
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        HandleInput(InputSnapshot.Read(), gameStateManager);
    }

    /// <summary>Does what this tick's input asks, or runs the page's timers when it asks for nothing.</summary>
    /// <param name="now">This tick's input.</param>
    /// <param name="gameStateManager">The screens, for when the page is closed.</param>
    internal void HandleInput(InputSnapshot now, GameStateManager gameStateManager)
    {
        var presses = new InputPresses(now, _previousSnapshot);
        _previousSnapshot = now;
        if (ListenPageControls.WasClosePressed(presses))
        {
            Silence();
            gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams));
            return;
        }

        if (ListenPageControls.WasAutoUpPressed(presses))
            _isAutoUp = !_isAutoUp;

        var step = ListenPageControls.GetStep(presses);
        if (step != 0)
            MoveTo(_index + step);
        else
            RunTimers();
    }

    /// <summary>
    ///     The source's words as the fonts can print them: <c>$</c> as <c>S</c>, and nothing for the marks the fonts
    ///     lack.
    /// </summary>
    /// <param name="text">The source's words.</param>
    /// <returns>Words in the fonts' characters.</returns>
    internal static string ToDisplay(string text)
    {
        return new string([
            .. text.Replace('$', 'S').Where(character => ArcadeText.GetGlyphIndex(character) >= 0 || character == ' ')
        ]);
    }

    /// <summary>The entry the page is on.</summary>
    internal SoundTestEntry GetCurrentSoundTestEntry()
    {
        return Entries[_index];
    }

    /// <summary>Starts an entry: sends its sound number, or starts the transporter when it has none.</summary>
    /// <param name="soundTestEntry">The entry.</param>
    private static void Play(SoundTestEntry soundTestEntry)
    {
        if (soundTestEntry.SoundNumber is { } soundNumber)
            Sound.SendDirect(soundNumber);
        else
            Sound.PlayTransporter();
    }

    /// <summary>Stops whatever is playing: the transporter's sends, and the sound on the board.</summary>
    private static void Silence()
    {
        Sound.StopTransporter();
        Sound.SendDirect(SilenceNumber);
    }

    private void DrawLarge(SpriteBatch spriteBatch, string text, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.ArcadeText.MeasureLargeText(text));
        _textureSet.ArcadeText.DrawLargeFontText(spriteBatch, text, (ScreenSize.Width - width) / 2, PageLayout.ToPortY(y), TextPaletteIndex);
    }

    private void DrawSmall(SpriteBatch spriteBatch, string text, int y)
    {
        var width = ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.ArcadeText.MeasureSmallText(text));
        _textureSet.ArcadeText.DrawSmallFontText(spriteBatch, text, (ScreenSize.Width - width) / 2, PageLayout.ToPortY(y), TextPaletteIndex);
    }

    /// <summary>Moves to a sound, wrapping at either end, and starts it.</summary>
    /// <param name="index">The place in <see cref="Entries" />.</param>
    private void MoveTo(int index)
    {
        var count = Entries.Count;
        _index = ((index % count) + count) % count;
        StartSound();
    }

    /// <summary>
    ///     Sends the sound when the board has settled, and starts it again, or moves on in AUTO UP, when it has been left
    ///     for a while.
    /// </summary>
    private void RunTimers()
    {
        if (_settleTicksLeft > 0)
        {
            CountSettleTick();
            return;
        }

        _repeatTicksLeft--;
        CountQuietTick();
        if (_repeatTicksLeft > 0 || _quietTicks < QuietTicksNeeded)
            return;

        if (_isAutoUp)
            MoveTo(_index + 1);
        else
            StartSound();
    }

    /// <summary>Counts a tick of the wait after the sound was changed, and plays the sound when the wait is over.</summary>
    private void CountSettleTick()
    {
        _settleTicksLeft--;
        if (_settleTicksLeft > 0)
            return;

        Play(GetCurrentSoundTestEntry());
        _repeatTicksLeft = RepeatTicks;
    }

    /// <summary>Counts how many ticks in a row nothing has been heard.</summary>
    private void CountQuietTick()
    {
        var isSoundActive = Sound.IsPlaying() || Sound.IsTransporterRunning();
        if (isSoundActive)
            _quietTicks = 0;
        else
            _quietTicks++;
    }

    /// <summary>Silences the board; the sound itself is sent <see cref="SettleTicks" /> vblanks later (<c>SNDCYC</c>).</summary>
    private void StartSound()
    {
        Silence();
        _settleTicksLeft = SettleTicks;
        _repeatTicksLeft = 0;
        _quietTicks = 0;
    }
}
