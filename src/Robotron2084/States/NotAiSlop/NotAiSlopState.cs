using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Core;
using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.States.Models;
using Robotron2084.States.NotAiSlop.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.NotAiSlop;

/// <summary>The NOT AI SLOP screen: a brain finishes the words, and the screen waits for a key.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no such screen (notes §183).</item>
///         <item>
///             It stays until something is pressed or pushed, and then another screen takes over. Escape does not count
///             (<see cref="AnyInputDetector" />).
///         </item>
///         <item>
///             It is not one of the attract cycle's screens, which start a game or open the menu page on some keys. Here every
///             other key does the same thing.
///         </item>
///         <item>
///             The sound board's crowd roar plays as the letter settles into its place. Like every sound on the screens before
///             a game, it is silent when ATTRACT MODE SOUND is off (<see cref="IBeforeAttractState" />). Leaving
///             the screen while it is playing stops it.
///         </item>
///     </list>
/// </remarks>
internal sealed class NotAiSlopState : IClosableGameState, IBeforeAttractState
{
    /// <summary>The sound board's number for the crowd roar: <c>CDR</c>, "CROWD ROAR" (see <see cref="BoardSounds" />).</summary>
    private const int CrowdRoarSoundNumber = 0x3A;

    private readonly AnyInputDetector _anyInputDetector = new();
    private readonly Func<IGameState> _createNextState;
    private readonly Action? _onClosed;
    private readonly NotAiSlopScene _scene;

    /// <summary>The snow behind and in front of the brain, or null out of season (notes §169).</summary>
    private readonly Snowstorm? _snowstorm;

    private readonly TextureSet _textureSet;

    /// <summary>Opens the screen.</summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="createNextState">Makes the screen that comes after this one.</param>
    /// <param name="onClosed">Called when the screen is left, however it is left. Null when nothing needs to know.</param>
    public NotAiSlopState(GameStateParams gameStateParams, Func<IGameState> createNextState, Action? onClosed = null)
        : this(gameStateParams, createNextState, CreateScene(gameStateParams.TextureSet), onClosed)
    {
    }

    /// <summary>Opens the screen on a scene that has already been set (test hook).</summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="createNextState">Makes the screen that comes after this one.</param>
    /// <param name="scene">The scene.</param>
    /// <param name="onClosed">Called when the screen is left, however it is left. Null when nothing needs to know.</param>
    internal NotAiSlopState(GameStateParams gameStateParams, Func<IGameState> createNextState, NotAiSlopScene scene,
        Action? onClosed = null)
    {
        _createNextState = createNextState;
        _onClosed = onClosed;
        _scene = scene;
        _textureSet = gameStateParams.TextureSet;
        if (XmasSeason.IsNow(gameStateParams.TimeProvider))
            _snowstorm = new Snowstorm(_textureSet.SnowflakeTexture, _textureSet.SmallSnowflakeTexture, gameStateParams.Random);

        // The screen this one was opened from may have left the entries holding any colours.
        _textureSet.BlitterDraw.GamePalette?.ResetToDefault(
            [NotAiSlopTuning.WhiteTextPaletteIndex, NotAiSlopTuning.NoticePaletteIndex]);
    }

    /// <summary>
    ///     Stops the crowd roar, if it is still playing, so that it does not play on over the next screen, and says that the
    ///     screen has been left.
    /// </summary>
    /// <remarks>When there is nothing to stop, the sound board is left alone, because stopping it makes a click.</remarks>
    public void Close()
    {
        if (IsLetterInPlace() && Sound.IsPlaying())
            Sound.StopRobotronSounds();

        _onClosed?.Invoke();
    }

    /// <summary>Draws the scene, and in December the snow: the far flakes behind the brain, the near ones in front, and none over the text.</summary>
    /// <param name="spriteBatch">What the screen is drawn with.</param>
    /// <param name="font">Not used: the text is in the arcade's own fonts.</param>
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _snowstorm?.DrawBehindLogos(spriteBatch, _textureSet.BlitterDraw);
        _scene.DrawBrain(spriteBatch, _textureSet);
        _snowstorm?.DrawInFrontOfLogos(spriteBatch, _textureSet.BlitterDraw);
        _scene.DrawText(spriteBatch, _textureSet);
    }

    /// <summary>Reads the keyboard and every gamepad, and moves the scene on, or moves on to the next screen.</summary>
    /// <param name="gameTime">Not used. The scene counts in <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="gameStateManager">Moves on to the next screen.</param>
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        Advance(Keyboard.GetState(), ReadGamePads(), gameStateManager);
    }

    /// <summary>Moves the scene on by a tick, or moves on to the next screen, given what the inputs are doing.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    /// <param name="gamePadStates">What every gamepad is doing this tick.</param>
    /// <param name="gameStateManager">Moves on to the next screen.</param>
    internal void Advance(KeyboardState keyboardState, IReadOnlyList<GamePadState> gamePadStates, GameStateManager gameStateManager)
    {
        var wasAnythingPressed = _anyInputDetector.Advance(keyboardState, gamePadStates);
        if (wasAnythingPressed)
        {
            gameStateManager.TransitionTo(_createNextState());
            return;
        }

        UpdateScene();
        _snowstorm?.Update();
    }

    /// <summary>Makes the scene, with its lines measured in the arcade's fonts.</summary>
    private static NotAiSlopScene CreateScene(TextureSet textureSet)
    {
        var arcadeText = textureSet.ArcadeText;
        var heartOffset = arcadeText.MeasureLargeText(NotAiSlopScene.HeartLineText);
        var letterOffset = arcadeText.MeasureLargeText(NotAiSlopScene.LineWithoutLetter);
        var letterWidth = arcadeText.MeasureLargeText(NotAiSlopScene.Letter) - HudLayout.LargeFontTrailingBlankPixels;
        var promptWidth = arcadeText.MeasureLargeText(NotAiSlopScene.Prompt) - HudLayout.LargeFontTrailingBlankPixels;

        return new NotAiSlopScene(new NotAiSlopTextSizes(
            ScreenSize.ToPortPixelsFromArcadePixels(heartOffset),
            ScreenSize.ToPortPixelsFromArcadePixels(heartOffset + textureSet.HeartTexture.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(letterOffset),
            ScreenSize.ToPortPixelsFromArcadePixels(letterOffset + letterWidth),
            ScreenSize.ToPortPixelsFromArcadePixels(promptWidth),
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeText.MeasureSmallText(NotAiSlopScene.Notice))));
    }

    /// <summary>Reads every gamepad there can be, not only the two the game is played with.</summary>
    private static GamePadState[] ReadGamePads()
    {
        return [.. Enumerable.Range(0, GamePad.MaximumGamePadCount).Select(GamePad.GetState)];
    }

    /// <summary>Says whether the brain has put the letter down in its place.</summary>
    private bool IsLetterInPlace()
    {
        return _scene.Phase == NotAiSlopPhase.StandingStill;
    }

    /// <summary>Moves the scene on by a tick, and plays the crowd roar if that is the tick the letter settles on.</summary>
    private void UpdateScene()
    {
        var wasLetterInPlace = IsLetterInPlace();
        _scene.Update();
        if (!wasLetterInPlace && IsLetterInPlace())
            Sound.SendDirect(CrowdRoarSoundNumber);
    }

    /// <summary>Says whether it is snowing on the screen (test hook).</summary>
    internal bool IsSnowing()
    {
        return _snowstorm is not null;
    }
}
