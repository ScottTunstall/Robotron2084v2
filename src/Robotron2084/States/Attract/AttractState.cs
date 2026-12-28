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
///     itself. Every player is driven by a <see cref="DemoPlayerInputSource" />
///     (the port's phony player; the ROM's real one is the OS ROM's ATRSW2 writer).
///     Which game it is comes from the <see cref="DemoGameFactory" />: the arcade's one-player game, or two players
///     together (port only, notes §187).
///     The field, waves and death handling are the real <see cref="PlayField" /> /
///     <see cref="GameSession" /> machinery — the demo is a game, not a cutscene.
///     The arcade's attract rules, kept:
///     <list type="bullet">
///         <item>wave clears advance the wave, through the same tunnel state;</item>
///         <item>
///             a death rebuilds the field for the next life, but with two players together the one who died comes back on
///             the same field while the other plays on, as in a real game;
///         </item>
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
    private readonly DemoPlayerInputSource[] _demoPlayerInputSources;
    private readonly GameSession _gameSession;
    private readonly GameStateParams _gameStateParams;
    private readonly IPlayerInputSource _humanPlayerInputSource;
    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private readonly WaveTableReader _waveTableReader = new();
    private PlayField _playField;

    /// <summary>Starts a new demo game, of the kind whose turn it is.</summary>
    /// <param name="gameStateParams">The attract screens' shared things; its player input is the human's, watched for a press.</param>
    public AttractState(GameStateParams gameStateParams)
        : this(gameStateParams, gameStateParams.DemoGameFactory.Create())
    {
    }

    /// <summary>Plays a demo game from the wave its players are on: a new game, or one that goes on after its tunnel.</summary>
    /// <param name="gameStateParams">The attract screens' shared things; its player input is the human's, watched for a press.</param>
    /// <param name="demoGameSession">The demo game, whose players are each driven by a <see cref="DemoPlayerInputSource" />.</param>
    /// <exception cref="ArgumentException">A player of the game is not driven by a <see cref="DemoPlayerInputSource" />.</exception>
    public AttractState(GameStateParams gameStateParams, GameSession demoGameSession)
    {
        _gameStateParams = gameStateParams;
        _random = gameStateParams.Random;
        _demoPlayerInputSources = [.. demoGameSession.PlayerSlots.Select(GetDemoPlayerInputSource)];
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
        if (WasAnyButtonPressed())
        {
            gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
            return;
        }

        // The phony players reason about the field BEFORE they move this tick —
        // the same order PlayingState polls after its Update, except the AI needs
        // the pre-move sprite to decide its own move.
        BindDemoPlayers();
        _playField.Update(gameTime);

        // The demo's HUD is drawn from the session slot, whose score board and lives counter the field changes
        // directly (notes §97).

        if (_playField.IsWaveCleared())
        {
            HandleWaveCleared(gameStateManager);
            return;
        }

        if (IsSimultaneous())
        {
            HandleSimultaneousDeaths(gameStateManager);
            return;
        }

        if (_playField.IsPlayerDead())
            HandlePlayerDeath(gameStateManager);
    }

    /// <summary>Gets the input source that drives a player of a demo game.</summary>
    /// <param name="playerSlot">The player.</param>
    private static DemoPlayerInputSource GetDemoPlayerInputSource(PlayerSlot playerSlot)
    {
        if (playerSlot.PlayerInputSource is DemoPlayerInputSource demoPlayerInputSource)
            return demoPlayerInputSource;

        throw new ArgumentException("A demo game's player must be driven by a demo player input source.", nameof(playerSlot));
    }

    /// <summary>Says whether the human has just pressed any button.</summary>
    private bool WasAnyButtonPressed()
    {
        var humanInputState = _humanPlayerInputSource.Poll();
        return _buttonEdgeDetector.Advance(humanInputState).AnyPressed();
    }

    /// <summary>Shows the phony players the playfield as it is now.</summary>
    private void BindDemoPlayers()
    {
        foreach (var demoPlayerInputSource in _demoPlayerInputSources)
            demoPlayerInputSource.Bind(_playField);
    }

    /// <summary>Moves the demo on to the next wave, through the tunnel.</summary>
    /// <param name="gameStateManager">Moves the demo on to the tunnel.</param>
    private void HandleWaveCleared(GameStateManager gameStateManager)
    {
        AdvanceToNextWave();
        gameStateManager.TransitionTo(new WaveClearState(_gameStateParams, _gameSession, true));
    }

    /// <summary>Puts every player of the demo on the next wave, with nothing kept from the last one.</summary>
    /// <remarks>Original source: <c>GEXX</c>, where the wave counter skips 0 when it wraps.</remarks>
    private void AdvanceToNextWave()
    {
        foreach (var playerSlot in _gameSession.PlayerSlots)
        {
            playerSlot.Wave = (playerSlot.Wave % PlayingState.WaveCounterWrap) + 1;
            playerSlot.SavedWaveParams = null;
        }
    }

    /// <summary>Says whether two players are on the playfield together (port only).</summary>
    private bool IsSimultaneous()
    {
        return _gameSession.GameMode == GameMode.TwoPlayerSimultaneous;
    }

    /// <summary>
    ///     Shows the high score tables when both players of a two-player simultaneous demo are out of lives (port only). Until then
    ///     the playfield brings back a player who has died, and the turn passes to the one still in the game, whose score stays lit.
    /// </summary>
    /// <param name="gameStateManager">Moves the demo on to the high score tables.</param>
    private void HandleSimultaneousDeaths(GameStateManager gameStateManager)
    {
        if (_playField.Players.AreAllDead() && !_gameSession.AnyPlayerSlotHasLives())
        {
            gameStateManager.TransitionTo(AttractNavigation.CreateHighScoreTables(_gameStateParams));
            return;
        }

        if (!_gameSession.GetCurrent().HasLives())
            _gameSession.SwitchToPlayerWithLives();
    }

    /// <summary>Starts the demo player's next life, or shows the high score tables when they have none left.</summary>
    /// <param name="gameStateManager">Moves the demo on to the high score tables.</param>
    /// <remarks>
    ///     Original source: <c>RRG23.ASM</c> <c>PLEND</c>. The last life gone ends the game: "GAME OVER", then <c>ENDPRC</c>,
    ///     <c>GOV</c> and <c>LOGG1</c>, whose first act is the high score table (<c>JSR SCRCLR / JSR TABORG</c>), and only then
    ///     the family page again (notes §98.1). The demo's own score is not posted (notes §98.4, open question).
    /// </remarks>
    private void HandlePlayerDeath(GameStateManager gameStateManager)
    {
        SaveWaveForNextLife();
        if (!_gameSession.AnyPlayerSlotHasLives())
        {
            gameStateManager.TransitionTo(AttractNavigation.CreateHighScoreTables(_gameStateParams));
            return;
        }

        _playField = BuildField();
    }

    /// <summary>Keeps what is left of the wave, for the demo player's next life to start with.</summary>
    private void SaveWaveForNextLife()
    {
        _gameSession.GetCurrent().SavedWaveParams = _playField.GetWaveParamsForNextLife();
    }

    /// <summary>Builds the playfield for the wave the demo is on, with a player who is already out of lives taken out of play.</summary>
    private PlayField BuildField()
    {
        var slot = _gameSession.GetCurrent();
        // The demo is the same game, so a death keeps the survivors here too (notes §134).
        var waveParams = BozoMode.Apply(slot.SavedWaveParams ?? ReadFreshWave(slot.Wave), slot.GetSpareLives());
        WallColourCycle wallColourCycle = new();
        var playField = new PlayField(
            new EntityParams(_textureSet, NullGameEvents.Instance, _random, new PixelContactTestStrategy(new SpriteCollision())),
            new WaveStartParams(waveParams, new ArcadeBugParams()),
            CreatePlayfieldPlayersParams(),
            new PlayfieldDisplayParams(PlayfieldLayout.GetInnerBounds(), wallColourCycle, _textureSet.BlitterDraw.GamePalette));

        foreach (var player in playField.Players.GetPlayersWithNoLivesRemaining())
            player.TakeOutOfPlay();

        return playField;
    }

    /// <summary>Makes what the playfield needs to put the demo's players on it, one or two. They can be killed.</summary>
    private PlayfieldPlayersParams CreatePlayfieldPlayersParams()
    {
        PlayerStateParams[] playerStateParams =
        [
            .. _gameSession.PlayerSlots.Select(playerSlot =>
                new PlayerStateParams(playerSlot.PlayerInputSource, playerSlot.LivesCounter, playerSlot.ScoreBoard))
        ];
        return new PlayfieldPlayersParams(playerStateParams[0], playerStateParams.ElementAtOrDefault(1), invincibleForTesting: false);
    }

    /// <summary>Reads a wave of the demo's own game style and game mode, with its Christmas extras when it is December.</summary>
    /// <param name="waveNumber">The wave number.</param>
    private WaveParams ReadFreshWave(int waveNumber)
    {
        var gameStyle = _gameSession.GameSettings.GameStyle;
        var waveParams = _waveTableReader.ReadWave(waveNumber, gameStyle, _gameSession.GameMode);
        return XmasElectrodeSeason.Apply(waveParams, gameStyle, _gameStateParams.TimeProvider);
    }

    /// <summary>Gets the wave the demo is playing (test hook).</summary>
    internal int GetDemoWave()
    {
        return _gameSession.GetCurrent().Wave;
    }

    /// <summary>Gets the playfield the demo is being played on (test hook).</summary>
    internal PlayField GetPlayField()
    {
        return _playField;
    }

    /// <summary>Gets the game the demo is playing (test hook).</summary>
    internal GameSession GetGameSession()
    {
        return _gameSession;
    }
}
