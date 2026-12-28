using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input.Models;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.DeveloperTools;

/// <summary>
///     A SPEECH TEST page (the GORF, BERZERK or GENERAL SPEECH TEST, opened from the DEVELOPER TOOLS page, closed with F10 back to it): every speech line in one folder, one at
///     a time, so each can be heard.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no speech sound chip, so this page is not in the arcade game (notes §149).</item>
///         <item>It works like the SOUND TEST page (<see cref="SoundTestState" />) and looks like it.</item>
///         <item>The page's controls are in <see cref="ListenPageControls" />.</item>
///         <item>
///             A line is spoken on the speech voice (<see cref="Speech" />), so moving to another line never cuts it off:
///             the new line waits until the one being spoken has finished.
///         </item>
///         <item>
///             Left alone, a line is spoken again a short while after it has finished. In AUTO UP the page moves on to the
///             next line instead.
///         </item>
///     </list>
/// </remarks>
public sealed class SpeechTestState : IGameState
{
    private const int DescriptionRow = 85;
    private const string DescriptionWords = "SPEECH SAMPLE";
    private const int ExitRow = 171;

    private const string HeadingWord = "SPEECH ";

    private const int InstructionsRow = 138;

    private const int NameRow = 60;

    private const int NumberRow = 35;

    private const int PositionRow = 100;

    /// <summary>How many port ticks a line is left alone, after it has finished, before it is spoken again.</summary>
    private const int RepeatTicks = 64;

    private const int SecondInstructionRow = 147;

    private const int ThirdInstructionRow = 156;

    /// <summary>The palette index the page draws in: the game's white, as the SOUND TEST page does.</summary>
    private const int TextPaletteIndex = 9;

    private readonly string _description;

    private readonly GameStateParams _gameStateParams;

    /// <summary>The names of this page's lines, in the order of <see cref="SpeechLinePaths" />.</summary>
    private readonly IReadOnlyList<string> _lineNames;

    private readonly TextureSet _textureSet;
    private int _index;
    private bool _isAutoUp;
    private InputSnapshot _previousSnapshot;
    private int _quietTicks;

    /// <summary>Opens the page on the first line in a folder, and speaks it.</summary>
    /// <param name="gameStateParams">The attract sequence's shared services.</param>
    /// <param name="folder">The content folder under <c>Content/Speech/</c>: one of <see cref="SpeechFolders" />.</param>
    public SpeechTestState(GameStateParams gameStateParams, string folder)
    {
        _gameStateParams = gameStateParams;
        _description = $"{folder.ToUpperInvariant()} {DescriptionWords}";
        _lineNames = SpeechFolders.GetLineNames(folder);
        _textureSet = gameStateParams.TextureSet;
        _previousSnapshot = InputSnapshot.Read();
        if (_textureSet.BlitterDraw.GamePalette is { } palette)
            palette.ResetToDefault(TextPaletteIndex);

        SpeakCurrentLine();
    }

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        var number = (_index + 1).ToString(CultureInfo.InvariantCulture);
        DrawLarge(spriteBatch, HeadingWord + number, NumberRow);
        DrawLarge(spriteBatch, SoundTestState.ToDisplay(GetCurrentLineName()), NameRow);
        DrawSmall(spriteBatch, _description, DescriptionRow);
        var autoUpWord = "OFF";
        if (_isAutoUp)
            autoUpWord = "ON";

        DrawSmall(spriteBatch, $"{_index + 1} OF {_lineNames.Count}   AUTO UP {autoUpWord}", PositionRow);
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
            gameStateManager.TransitionTo(new DeveloperToolsState(_gameStateParams));
            return;
        }

        if (ListenPageControls.WasAutoUpPressed(presses))
            _isAutoUp = !_isAutoUp;

        var step = ListenPageControls.GetStep(presses);
        if (step != 0)
            MoveTo(_index + step);
        else
            RunTimer();
    }

    /// <summary>Gets the name of the line the page is on, or an empty string when there are no lines.</summary>
    internal string GetCurrentLineName()
    {
        if (_lineNames.Count == 0)
            return string.Empty;

        return _lineNames[_index];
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

    /// <summary>Moves to a line, wrapping at either end, and speaks it.</summary>
    /// <param name="index">The place in the list of lines.</param>
    private void MoveTo(int index)
    {
        var count = _lineNames.Count;
        if (count == 0)
            return;

        _index = ((index % count) + count) % count;
        SpeakCurrentLine();
    }

    /// <summary>Once the speech has been quiet for a while, speaks the line again, or moves on in AUTO UP.</summary>
    private void RunTimer()
    {
        if (Speech.IsBusy())
        {
            _quietTicks = 0;
            return;
        }

        _quietTicks++;
        if (_quietTicks < RepeatTicks)
            return;

        if (_isAutoUp)
            MoveTo(_index + 1);
        else
            SpeakCurrentLine();
    }

    /// <summary>Asks for the current line. It waits for any line still being spoken, which is never cut off.</summary>
    private void SpeakCurrentLine()
    {
        _quietTicks = 0;
        var lineName = GetCurrentLineName();
        if (lineName.Length > 0)
            Speech.Say(lineName);
    }
}
