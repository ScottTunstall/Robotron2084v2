using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Events;
using Robotron2084.Graphics;
using Robotron2084.Hud;
using Robotron2084.Input;
using Robotron2084.Palette;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Session.Models;
using Robotron2084.States.Gameplay;
using Robotron2084.States.Menus;
using Robotron2084.States.Models;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;

namespace Robotron2084.States.Attract;

/// <summary>
///     The arcade's FANCY ATTRACT MODE (notes §94; the listing gives this game no page label, §123) — the machine plays
///     itself. A one-player game driven by <see cref="DemoPlayerInputSource" />
///     (the port's phony player; the ROM's real one is the OS ROM's ATRSW2 writer).
///     The field, waves and death handling are the real <see cref="PlayField" /> /
///     <see cref="GameSession" /> machinery — the demo is a game, not a cutscene.
///     The arcade's attract rules, kept:
///     <list type="bullet">
///         <item>wave clears advance the wave, through the same tunnel state;</item>
///         <item>a death rebuilds the field for the next life;</item>
///         <item>
///             losing ALL lives silently starts a NEW game — never a high-score entry
///             (the OS ROM just replays the demo);
///         </item>
///         <item>
///             any human START/FIRE press breaks back to the title screen (the arcade
///             accepts coin/start any time attract is running).
///         </item>
///     </list>
/// </summary>
public sealed class AttractState : IGameState, IAttractState
{
    private readonly ButtonEdgeDetector _buttonEdgeDetector = new();
    private readonly DemoPlayerInputSource _demoPlayerInputSource;
    private readonly GameSession _gameSession;
    private readonly GameStateParams _gameStateParams;
    private readonly IPlayerInputSource _humanPlayerInputSource;
    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private readonly WaveTableReader _waveTableReader = new();
    private PlayField _playField;

    /// <summary>Starts a new demo game at its first wave.</summary>
    /// <param name="gameStateParams">The attract screens' shared things; its player input is the human's, watched for a press.</param>
    public AttractState(GameStateParams gameStateParams)
        : this(gameStateParams, CreateDemoGame(gameStateParams.Random))
    {
    }

    /// <summary>Carries on a demo game, at the wave its player is on: after its tunnel, the demo plays its next wave.</summary>
    /// <param name="gameStateParams">The attract screens' shared things; its player input is the human's, watched for a press.</param>
    /// <param name="demoGameSession">The demo game, whose one player is driven by a <see cref="DemoPlayerInputSource" />.</param>
    /// <exception cref="ArgumentException">The game's player is not driven by a <see cref="DemoPlayerInputSource" />.</exception>
    public AttractState(GameStateParams gameStateParams, GameSession demoGameSession)
    {
        _gameStateParams = gameStateParams;
        _random = gameStateParams.Random;
        _demoPlayerInputSource = GetDemoPlayerInputSource(demoGameSession);
        _textureSet = gameStateParams.TextureSet;
        _humanPlayerInputSource = gameStateParams.PlayerInputSource;
        _gameSession = demoGameSession;
        _playField = BuildField();
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _playField.Draw(spriteBatch);
        ArcadeHud.DrawScoresAndLives(spriteBatch, _textureSet, _gameSession, PlayfieldLayout.GetInnerBounds(), false);
        ArcadeHud.DrawWaveMessage(spriteBatch, _textureSet, _gameSession.GetCurrent().Wave);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        // A human at the coin door opens the menu page (arcade: start works
        // any time attract is running; port: the game is chosen on the menu).
        var humanInputState = _humanPlayerInputSource.Poll();
        if (_buttonEdgeDetector.Advance(humanInputState).AnyPressed())
        {
            gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
            return;
        }

        // The phony player reasons about the field BEFORE it moves this tick —
        // the same order PlayingState polls after its Update, except the AI needs
        // the pre-move sprite to decide its own move.
        _demoPlayerInputSource.Bind(_playField);
        _playField.Update(gameTime);

        // The demo's HUD is drawn from the session slot, whose score board and lives counter the field changes
        // directly (notes §97).

        if (_playField.IsWaveCleared())
        {
            var playerSlot = _gameSession.GetCurrent();
            playerSlot.Wave = (playerSlot.Wave % PlayingState.WaveCounterWrap) + 1; // ROM GEXX: skip 0
            playerSlot.SavedWaveParams = null;
            gameStateManager.TransitionTo(new WaveClearState(_gameStateParams, _gameSession, true));
            return;
        }

        if (_playField.IsPlayerDead())
        {
            _gameSession.GetCurrent().SavedWaveParams = _playField.GetWaveParamsForNextLife();

            if (!_gameSession.AnyPlayerSlotHasLives())
            {
                // RRG23 PLEND: the last life gone ends the game — "GAME OVER", then
                // ENDPRC → GOV → LOGG1, whose first act is the high score TABLE
                // (`JSR SCRCLR / JSR TABORG`), and only then the family page again
                // (notes §98.1). The demo's own score is NOT posted (notes §98.4,
                // open question).
                gameStateManager.TransitionTo(AttractNavigation.CreateHighScoreTables(_gameStateParams));
                return;
            }

            _playField = BuildField();
        }
    }

    /// <summary>Makes a new one-player demo game, driven by a <see cref="DemoPlayerInputSource" />.</summary>
    /// <param name="random">The game's shared source of random numbers.</param>
    private static GameSession CreateDemoGame(Random random)
    {
        var demoPlayerInputSource = new DemoPlayerInputSource(random);
        return GameSession.CreateNewGame(demoPlayerInputSource, 1);
    }

    /// <summary>Gets the input source that drives a demo game's player.</summary>
    /// <param name="demoGameSession">The demo game.</param>
    private static DemoPlayerInputSource GetDemoPlayerInputSource(GameSession demoGameSession)
    {
        if (demoGameSession.GetCurrent().PlayerInputSource is DemoPlayerInputSource demoPlayerInputSource)
            return demoPlayerInputSource;

        throw new ArgumentException("A demo game's player must be driven by a demo player input source.", nameof(demoGameSession));
    }

    private PlayField BuildField()
    {
        var slot = _gameSession.GetCurrent();
        // The demo is the same game, so a death keeps the survivors here too (notes §134). It is the arcade's demo, so it
        // plays the CLASSIC waves whatever the game style.
        var waveParams = BozoMode.Apply(slot.SavedWaveParams ?? ReadFreshWave(slot.Wave), slot.GetSpareLives());
        WallColourCycle wallColourCycle = new();
        return new PlayField(
            new EntityParams(_textureSet, NullGameEvents.Instance, _random, new PixelContactTestStrategy(new SpriteCollision())),
            new WaveStartParams(waveParams, new ArcadeBugParams()),
            new PlayfieldPlayersParams(new PlayerStateParams(_demoPlayerInputSource, slot.LivesCounter, slot.ScoreBoard), invincibleForTesting: false),
            new PlayfieldDisplayParams(PlayfieldLayout.GetInnerBounds(), wallColourCycle, _textureSet.BlitterDraw.GamePalette));
    }

    /// <summary>Reads a wave of the CLASSIC one-player game, with its Christmas trees when it is December.</summary>
    /// <param name="waveNumber">The wave number.</param>
    private WaveParams ReadFreshWave(int waveNumber)
    {
        var waveParams = _waveTableReader.ReadWave(waveNumber, GameStyle.Classic, GameMode.OnePlayer);
        return XmasElectrodeSeason.Apply(waveParams, GameStyle.Classic, _gameStateParams.TimeProvider);
    }

    /// <summary>Gets the wave the demo is playing (test hook).</summary>
    internal int GetDemoWave()
    {
        return _gameSession.GetCurrent().Wave;
    }
}
