using Microsoft.Xna.Framework.Input;
using Robotron2084.Input.Models;

namespace Robotron2084.Input;

/// <summary>
///     Everything the DEFINE INPUTS page edits (notes §101): both players' eight
///     bindings plus the port's global PAUSE key. Port-only — the cabinet's wiring is
///     fixed — and saved to <c>%LocalAppData%\Robotron2084\controls.ini</c> so a
///     definition survives a restart.
/// </summary>
public sealed class ControlSettings
{
    /// <summary>How many players the page shows columns for (the arcade's PLRCNT maximum).</summary>
    public const int PlayerCount = 2;

    /// <summary>
    ///     The port's fire alias: the pad's A button, on top of the bound SHOOT directions.
    ///     Fixed, not rebindable — the DEFINITIONS page binds the eight stick directions and the pause
    ///     line, and this is the fallback a player expects without setting anything up.
    /// </summary>
    private const Buttons FireAliasButton = Buttons.A;

    /// <summary>How far the pad's trigger must be pulled to count as fire (a trigger is an axis).</summary>
    private const float FireTriggerThreshold = 0.5f;

    /// <summary>
    ///     The port's skip-wave test keys: either one skips the wave. Fixed, like the other port-only keys in this block.
    /// </summary>
    private const Keys SkipWaveKey = Keys.N;

    /// <inheritdoc cref="SkipWaveKey" />
    private const Keys SkipWaveEnterKey = Keys.Enter;

    /// <inheritdoc cref="StartOneKey" />
    private const Buttons StartOneButton = Buttons.Start;

    /// <summary>
    ///     The keyboard keys that start player 1's game. Fixed, not rebindable: the arcade's START 1 /
    ///     START 2 are cabinet buttons on their own keys. On an attract screen they open the menu page.
    /// </summary>
    private const Keys StartOneKey = Keys.D1;

    /// <inheritdoc cref="StartOneKey" />
    private const Keys StartOneNumPadKey = Keys.NumPad1;

    /// <inheritdoc cref="StartTwoKey" />
    private const Buttons StartTwoButton = Buttons.Back;

    /// <summary>The keyboard keys that start a two-player game. Fixed, like <see cref="StartOneKey" />.</summary>
    private const Keys StartTwoKey = Keys.D2;

    /// <inheritdoc cref="StartTwoKey" />
    private const Keys StartTwoNumPadKey = Keys.NumPad2;

    private readonly PlayerControls[] _players = [new(), new()];

    /// <summary>
    ///     The global PAUSE binding, default <c>P</c>. ONE binding, not a key/pad pair: whichever
    ///     device the page captured it on is the one it lives on (notes §101).
    /// </summary>
    public InputBinding Pause { get; set; } = InputBinding.CreateKey(Keys.P);

    /// <summary>Both players' controls, player 1 first.</summary>
    public PlayerControls this[int playerIndex] => _players[playerIndex];

    /// <summary>The port's factory settings: see <see cref="PlayerControls.CreateDefaults" />.</summary>
    public static ControlSettings CreateDefaults()
    {
        var controlSettings = new ControlSettings();
        controlSettings.ResetToDefaults();
        return controlSettings;
    }

    /// <summary>True while the pause binding is held.</summary>
    public bool IsPauseHeld(KeyboardState keyboardState, GamePadState playerOneGamePadState, GamePadState playerTwoGamePadState)
    {
        return Pause.IsHeld(keyboardState, playerOneGamePadState, playerTwoGamePadState);
    }

    /// <summary>
    ///     Reads one player's controls into the state the game consumes. The start buttons
    ///     are NOT bindable (the arcade's START 1 / START 2 have their own keys), so they stay
    ///     hardwired here, as do the two
    ///     long-standing port aliases: Space as a fire button and <c>N</c> or <c>Enter</c> as the
    ///     skip-wave test keys (<c>P</c> is PAUSE, not skip-wave).
    /// </summary>
    public PlayerInputState ReadPlayer(int playerIndex, KeyboardState keyboardState, GamePadState playerOneGamePadState, GamePadState playerTwoGamePadState)
    {
        var controls = _players[playerIndex];
        var move = controls.GetMoveDirection(keyboardState, playerOneGamePadState, playerTwoGamePadState);
        var shoot = controls.GetShootDirection(keyboardState, playerOneGamePadState, playerTwoGamePadState);
        var ownPad = playerOneGamePadState;
        if (playerIndex == 1)
            ownPad = playerTwoGamePadState;

        var fire = controls.IsFiring(keyboardState, playerOneGamePadState, playerTwoGamePadState)
                   || ownPad.IsButtonDown(FireAliasButton)
                   || ownPad.Triggers.Right > FireTriggerThreshold;

        return new PlayerInputState(
            move,
            shoot,
            fire,
            keyboardState.IsKeyDown(SkipWaveKey) || keyboardState.IsKeyDown(SkipWaveEnterKey),
            keyboardState.IsKeyDown(StartOneKey) || keyboardState.IsKeyDown(StartOneNumPadKey) || playerOneGamePadState.IsButtonDown(StartOneButton),
            keyboardState.IsKeyDown(StartTwoKey) || keyboardState.IsKeyDown(StartTwoNumPadKey) || playerOneGamePadState.IsButtonDown(StartTwoButton));
    }

    /// <summary>The page's <c>R</c>: every line back to the factory scheme.</summary>
    public void ResetToDefaults()
    {
        for (var playerIndex = 0; playerIndex < PlayerCount; playerIndex++)
            _players[playerIndex] = PlayerControls.CreateDefaults(playerIndex);

        Pause = InputBinding.CreateKey(Keys.P);
    }
}
