using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Hud;
using Robotron2084.Input;
using Robotron2084.Input.Extensions;
using Robotron2084.Input.Models;
using Robotron2084.Palette;
using Robotron2084.Persistence;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.Session.GeneralSpeech;
using Robotron2084.Session.Models;
using Robotron2084.Session.RobotSpeech;
using Robotron2084.States.Attract;
using Robotron2084.States.Models;
using Robotron2084.States.ScoreEntry;
using Robotron2084.Tuning;
using Robotron2084.Waves;

namespace Robotron2084.States.Gameplay;

/// <summary>
///     The in-game state: owns the current <see cref="PlayField" /> for the player
///     whose turn it is, plus the <see cref="GameSession" /> that keeps every player's
///     score, lives and wave.
///     Turn handling is the arcade's (RRG23 PLEND/PLEND3/PLE1B): a death takes a life
///     and, in a 2-player game, hands the turn to the other player if they still have
///     lives — who resumes at THEIR own wave. When nobody has lives the game ends; when
///     only the player who just died is out, the ROM shows "PLAYER n GAME OVER"
///     before the other one resumes. A wave clear advances the CURRENT player's wave.
///     A two-player simultaneous game (port only) puts both players on one field instead: a player who dies comes
///     back on the same field after a short wait while the other plays on, a player out of lives drops out while the
///     other plays on, with a white "GAME OVER" taking turns with their score in the HUD, the game ends when both are
///     out, and a wave clear moves both players on to the next wave together.
///     The HUD is the arcade's too (notes §58): each player's score in the top band at
///     their own column, their spare lives as spare-life icons to its right, and the wave
///     indicator at the bottom of the screen.
/// </summary>
public sealed class PlayingState : IGameState
{
    /// <summary>
    ///     The wave counter is one byte, so it wraps here (ROM <c>GEXX</c>). A player's wave number is divided by this
    ///     and the remainder, plus one, becomes <see cref="PlayerSlot.Wave" />, so the wave number goes back to the start
    ///     after this many.
    /// </summary>
    internal const int WaveCounterWrap = 255;

    private readonly GameEventHub _gameEventHub = new();
    private readonly GameSession _gameSession;
    private readonly GameStateParams _gameStateParams;
    private readonly GameSettings _gameSettings;

    private readonly HighScorePages _highScorePages;
    private readonly PauseToggle _pauseToggle = new();
    private readonly Random _random;
    private readonly SkipWaveDetector _skipWaveDetector = new();
    private readonly TextureSet _textureSet;
    private readonly WaveParamsFactory _waveParamsFactory;
    private int _playerOutMessageTicks;

    // "PLAYER n GAME OVER" (ROM NAP $60)
    private int _playerOutNumber;

    // In a simultaneous game, the tick each player who is out of the game went out on, by their number. A player
    // already out when this state starts went out on tick 0.
    private readonly Dictionary<int, int> _playerOutTicks = [];

    private PlayField _playField;
    private int _ticks; // the ticks this state has run, not counting a pause
    private int _turnMessageTicks; // "PLAYER n" at a 2-player turn start (ROM NAP 115)

    /// <summary>Makes the state for the wave the current player is about to play.</summary>
    /// <param name="gameStateParams">The texture set, the high score table and the shared source of random numbers.</param>
    /// <param name="gameSession">The game in progress: its players, and whose turn it is.</param>
    /// <param name="isStartOfTurn">
    ///     True when a turn is starting, which is at the start of the game. The arcade shows whose
    ///     turn it is then, and after a death, but not when a player goes on from one wave to the next.
    /// </param>
    /// <remarks>
    ///     Original source: <c>RRG23.ASM</c> <c>PLS000</c>, <c>LDA PCFLG / BNE PLS00C</c> ("NO DEATH.. NO MESSIE POOH");
    ///     <c>PCFLG</c> is set when a game starts and is left set when the player dies. Disassembly: <c>$27E7</c>.
    /// </remarks>
    public PlayingState(GameStateParams gameStateParams, GameSession gameSession, bool isStartOfTurn = false)
    {
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _highScorePages = gameStateParams.HighScorePages;
        _gameSession = gameSession;
        _random = gameStateParams.Random;
        _gameSettings = gameSession.GameSettings;
        _waveParamsFactory = new WaveParamsFactory(gameSession.GameSettings, gameSession.GameMode, TimeProvider.System);
        _gameEventHub.Subscribe(new PlayerKilledSpeechListener(gameSession));
        _gameEventHub.Subscribe(new HulkKilledFamilyMemberSpeechListener(gameSession));
        _gameEventHub.Subscribe(new EvilOttosArrivedSpeechListener(gameSession));
        _gameEventHub.Subscribe(new BonusWaveStartedSpeechListener(gameSession));
        _gameEventHub.Subscribe(new TimeLimitCountdownSpeechListener(gameSession));
        _gameEventHub.Subscribe(new RescueDeniedSpeechListener(gameSession));
        _gameEventHub.Subscribe(new PlayerActionSpeechListener(gameSession.RobotTaunts));
        foreach (var playerSlot in gameSession.PlayerSlots.Where(playerSlot => !playerSlot.HasLives()))
            _playerOutTicks.Add(playerSlot.Number, 0);
        _playField = BuildField();
        if (isStartOfTurn)
            AnnounceTurn();
    }

    /// <summary>
    ///     Starts a game in one of the port's three modes (notes §101), giving each player
    ///     their OWN input source — which is the point of the DEFINITIONS page, since player
    ///     2 no longer has to share player 1's controls. The mode is what F1/F2/F3 select on
    ///     the menu page; TWO PLAYER SIMULTANEOUS puts both players on the field at once, player 2 with their own
    ///     sprites.
    ///     A <see cref="GameStyle.Classic" /> game starts with the arcade's start sound. An
    ///     <see cref="GameStyle.Extended" /> game starts without it, so nothing plays over the Berzerk robot's speech.
    /// </summary>
    /// <param name="controlSettings">The keys and buttons the players have chosen.</param>
    /// <param name="gameSettings">
    ///     The GAME ADJUSTMENT settings (notes §131): TURNS PER PLAYER is the lives each player starts
    ///     with, EXTRA MAN EVERY the score that earns a spare life, and DIFFICULTY OF PLAY nudges every
    ///     wave's tuning.
    /// </param>
    /// <param name="mode">How many people are playing, and whether two of them take turns.</param>
    /// <param name="textureSet">The texture set that everything is drawn with.</param>
    /// <param name="highScorePages">The high score tables, one for each game style; the game's scores are offered to its style's table when it ends.</param>
    /// <param name="random">The game's shared source of random numbers.</param>
    /// <param name="startingWave">The wave the game starts at.</param>
    public static PlayingState CreateNewGame(ControlSettings controlSettings, GameSettings gameSettings, GameMode mode,
        TextureSet textureSet, HighScorePages highScorePages, Random random, int startingWave = PlayerTuning.StartingWaveNumber)
    {
        var playerOneBoundPlayerInputSource = new BoundPlayerInputSource(controlSettings, 0);
        var playerTwoBoundPlayerInputSource = new BoundPlayerInputSource(controlSettings, 1);
        if (gameSettings.GameStyle == GameStyle.Classic)
            Sound.Play(StartSoundFor(mode));
        return new PlayingState(
            new GameStateParams(textureSet, highScorePages, controlSettings, playerOneBoundPlayerInputSource, gameSettings, random,
                TimeProvider.System),
            GameSession.CreateNewGame(mode, playerOneBoundPlayerInputSource, playerTwoBoundPlayerInputSource, controlSettings, gameSettings,
                startingWave), true);
    }

    /// <summary>True while the player has paused the game (port only, notes §101).</summary>
    public bool IsPaused => _pauseToggle.IsPaused;

    /// <inheritdoc />
    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        // While the arcade shows whose turn it is, the wave has not been set up: only the wall and the scores are on the screen.
        if (IsAnnouncingTurn())
            _playField.DrawWall(spriteBatch);
        else
            _playField.Draw(spriteBatch);

        ArcadeHud.DrawScoresAndLives(spriteBatch, _textureSet, _gameSession, PlayfieldLayout.GetInnerBounds(),
            playerNumbersShowingGameOver: GetPlayerNumbersShowingGameOver());
        ArcadeHud.DrawWaveMessage(spriteBatch, _textureSet, _playField.WaveParams);

        if (_pauseToggle.IsPaused)
            // Port-only banner, in the wave's own message colour so it reads as part of
            // the cabinet's vocabulary rather than a debug overlay.
            ArcadeHud.DrawLargeTextInMiddle(
                spriteBatch,
                _textureSet,
                "PAUSED",
                PlayfieldLayout.GetInnerBounds(),
                WavePaletteTables.GetElectrodePaletteIndex(_gameSession.GetCurrent().Wave));

        if (_playerOutMessageTicks > 0)
        {
            // ROM string 75: "PLAYER n" at $3F79 then "GAME OVER" at $3E86.
            var messagePaletteIndex = WavePaletteTables.GetElectrodePaletteIndex(_gameSession.GetCurrent().Wave);
            ArcadeHud.DrawMessageText(spriteBatch, _textureSet, $"PLAYER {_playerOutNumber}",
                HudLayout.PlayerTurnMessageColumn, HudLayout.PlayerGameOverMessageRow, messagePaletteIndex);
            ArcadeHud.DrawMessageText(spriteBatch, _textureSet, "GAME OVER", HudLayout.GameOverMessageColumn,
                HudLayout.GameOverMessageRow, messagePaletteIndex);
        }
        else if (IsAnnouncingTurn())
        {
            // ROM string 103: "PLAYER n" at $3F7A, in the wave's electrode colour
            // (PLS0D: LDA PSTCOL / STA TEXCOL), for NAP 115.
            ArcadeHud.DrawMessageText(
                spriteBatch,
                _textureSet,
                $"PLAYER {_gameSession.GetCurrent().Number}",
                HudLayout.PlayerTurnMessageColumn,
                HudLayout.PlayerTurnMessageRow,
                WavePaletteTables.GetElectrodePaletteIndex(_gameSession.GetCurrent().Wave));
        }
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        var snapshot = InputSnapshot.Read();
        UpdatePause(snapshot);
        if (_pauseToggle.IsPaused)
            return;

        CountTick();
        if (IsWaitingOnMessage())
            return;

        WaveStartSpeech.Say(_gameSession, _playField.WaveParams);
        _playField.Players.SetInvincibleForTesting(DeveloperKeys.PlayerInvincible);
        _playField.Update(gameTime);
        _gameSession.RobotTaunts.Tick(_gameSession, _playField);

        // The HUD is drawn from the session's slots. The field changes the slot's own score board and lives counter,
        // so what is drawn is always up to date (notes §97).

        // Asked on every tick, because the detector remembers the tick before.
        var isSkipWavePressed = WasSkipWavePressed(snapshot.KeyboardState);

        // Wave clear — checked before the death check. The port's skip-wave test key
        // (Enter) takes the same path.
        if (_playField.IsWaveCleared() || isSkipWavePressed)
        {
            HandleWaveCleared(gameStateManager);
            return;
        }

        if (IsLastLifeJustLostWithAStretcher())
        {
            StartLastLifeLost(gameStateManager);
            return;
        }

        if (IsSimultaneous())
        {
            HandleSimultaneousDeaths(gameStateManager);
            return;
        }

        // Death animation finished this frame.
        if (_playField.IsPlayerDead())
            HandlePlayerDeath(gameStateManager);
    }

    /// <summary>
    ///     Says whether a player shows a white "GAME OVER" where their score is just now: a player out of a simultaneous
    ///     game, in turn with their score.
    /// </summary>
    /// <param name="playerNumber">1 or 2.</param>
    internal bool IsShowingGameOverInScore(int playerNumber)
    {
        return _playerOutTicks.TryGetValue(playerNumber, out var outTick) && ArcadeHud.IsGameOverShownInScore(_ticks - outTick);
    }

    /// <summary>The number of the player shown as "PLAYER n GAME OVER" just now, or null when it is not shown (test hook).</summary>
    internal int? ShowingPlayerOutNumber => _playerOutMessageTicks > 0 ? _playerOutNumber : null;

    /// <summary>The field being played (test hook).</summary>
    internal PlayField GetPlayField()
    {
        return _playField;
    }

    /// <summary>Says whether the "PLAYER n" message is on the screen. The wave is not set up until it has gone.</summary>
    internal bool IsAnnouncingTurn()
    {
        return _turnMessageTicks > 0;
    }

    /// <summary>
    ///     The start sound for a mode: <c>ST1SND</c> for one player, <c>ST2SND</c> for two (RRG23 <c>SST01</c>, from
    ///     <c>PLRCNT</c>).
    /// </summary>
    private static SoundSequence StartSoundFor(GameMode mode)
    {
        return mode == GameMode.OnePlayer ? SoundTables.StartOnePlayer : SoundTables.StartTwoPlayers;
    }

    /// <summary>
    ///     Starts the "PLAYER n" message at the start of a turn in a two-player game. The arcade prints it in the middle of
    ///     the screen and waits before it rubs it out and sets the wave up.
    ///     A one-player game has no such message.
    /// </summary>
    /// <remarks>
    ///     Original source: <c>RRG23.ASM</c> <c>PLS0D</c>, <c>LDA PLRCNT / DECA / BEQ PLS0A</c> ("1 PLAYER GAME"), then
    ///     <c>NAP 115,PLS0B</c> ("PLAYER UP MESSAGE"). Disassembly: <c>$2803</c> to <c>$281A</c>.
    /// </remarks>
    private void AnnounceTurn()
    {
        _turnMessageTicks = 0;
        // Port only: in a simultaneous game both players are on the field, so it is nobody's turn.
        if (_gameSession.IsTwoPlayer() && !IsSimultaneous())
            _turnMessageTicks = ArcadeClock.ToPortTicksRoundedUp(ScreenTuning.PlayerTurnMessageArcadeFrames);
    }

    /// <summary>
    ///     Builds the playfield for whoever's turn it is, from their own state. In a simultaneous game both players are
    ///     put on it, player 1 first, and a player who is already out of lives is taken out of play at once. A player
    ///     coming back to a wave they died on is not protected, as in the arcade.
    /// </summary>
    private PlayField BuildField()
    {
        var playerSlot = _gameSession.GetCurrent();

        var waveParams = _waveParamsFactory.Create(playerSlot);

        var firstSlot = playerSlot;
        PlayerStateParams? secondPlayer = null;
        if (IsSimultaneous())
        {
            firstSlot = _gameSession.PlayerSlots[0];
            var secondSlot = _gameSession.PlayerSlots[1];
            secondPlayer = new PlayerStateParams(secondSlot.PlayerInputSource, secondSlot.LivesCounter, secondSlot.ScoreBoard);
        }

        WallColourCycle wallColourCycle = new();
        var playField = new PlayField(
            new EntityParams(_textureSet, _gameEventHub, _random, new PixelContactTestStrategy(new SpriteCollision())),
            new WaveStartParams(
                waveParams,
                new ArcadeBugParams(_gameSettings.TankShellBugEnabled, _gameSettings.BrainsChaseMikeyBugEnabled),
                _gameSession.FamilySlotsLeftOver),
            new PlayfieldPlayersParams(new PlayerStateParams(firstSlot.PlayerInputSource, firstSlot.LivesCounter, firstSlot.ScoreBoard), secondPlayer,
                playerProgChance: _gameSettings.PlayerProgChance),
            new PlayfieldDisplayParams(PlayfieldLayout.GetInnerBounds(), wallColourCycle, _textureSet.BlitterDraw.GamePalette));

        foreach (var player in playField.Players.GetPlayersWithNoLivesRemaining())
            player.TakeOutOfPlay();

        return playField;
    }

    /// <summary>
    ///     ROM PLEND → PLEND3 → PLE1B. <see cref="Player.Kill" /> has already taken the
    ///     life (the ROM's <c>PLSTRT</c> takes it when a life starts), so
    ///     the player's slot already holds the remaining count.
    /// </summary>
    private void HandlePlayerDeath(GameStateManager gameStateManager)
    {
        var deadPlayerSlot = _gameSession.GetCurrent();
        NoteFamilySlotsLeftOver();
        deadPlayerSlot.SavedWaveParams = _playField.GetWaveParamsForNextLife();
        deadPlayerSlot.RecordFamilyOnField(_playField.FamilyCountAtStart, _playField.GetRescuedFamilyCount());
        deadPlayerSlot.RecordRobotsOnField(_playField.RobotsThatCanBeKilledAtStart);

        if (_gameSession.IsTwoPlayer())
            // ROM PLE1B: the turn passes to the other player while they have lives.
            _gameSession.SwitchToPlayerWithLives();

        if (!_gameSession.AnyPlayerSlotHasLives())
        {
            // The score that ends the game is the CURRENT player's — but a 2-player
            // game offers both scores to the high-score table (RRTESTC checks
            // ZP1SCR and ZP2SCR), so the session hands over all of them.
            gameStateManager.TransitionTo(GameOverState.CreateFromSession(
                CreateGameOverParams(), _gameSession));
            return;
        }

        if (!deadPlayerSlot.HasLives() && _gameSession.IsTwoPlayer())
        {
            // ROM PLEND3: this player is out and the other still has lives — print
            // "PLAYER n GAME OVER" and wait NAP $60 before the turn passes.
            _playerOutNumber = deadPlayerSlot.Number;
            _playerOutMessageTicks = ArcadeClock.ToPortTicksRoundedUp(ScreenTuning.PlayerGameOverMessageArcadeFrames);
        }

        _playField = BuildField();
        AnnounceTurn();
    }

    /// <summary>
    ///     A simultaneous game's deaths (port only). A player who has finished dying and has lives left is brought back by
    ///     the field itself. One who has no lives left drops out, and the turn passes to the other, who plays on. Nothing
    ///     is put over the field: the HUD shows "GAME OVER" in turn with the score of the player who is out. When neither
    ///     player is left the game is over.
    /// </summary>
    /// <param name="gameStateManager">Moves the game on to the game over screens.</param>
    private void HandleSimultaneousDeaths(GameStateManager gameStateManager)
    {
        if (_playField.Players.AreAllDead() && !_gameSession.AnyPlayerSlotHasLives())
        {
            gameStateManager.TransitionTo(GameOverState.CreateFromSession(
                CreateGameOverParams(), _gameSession));
            return;
        }

        foreach (var player in _playField.Players.GetDeadPlayersWithNoLivesRemaining())
            _playerOutTicks.TryAdd(player.Number, _ticks);

        if (!_gameSession.GetCurrent().HasLives())
            _gameSession.SwitchToPlayerWithLives();
    }

    /// <summary>
    ///     ROM GEXEC0: the wave is cleared for whoever is playing — only THEIR wave
    ///     counter advances (<c>INC PWAV,X</c>, skipping 0) and only their state
    ///     carries over. In a simultaneous game (port only) both players were on the wave, so both move on.
    ///     A bonus wave (port only) comes between two waves, so clearing one does not advance the counter, and the next one
    ///     has to be earned afresh.
    /// </summary>
    private void HandleWaveCleared(GameStateManager gameStateManager)
    {
        // ROM GEXX/GEXX1: INC PWAV,X / BNE / INC PWAV,X — a byte counter that skips 0.
        var nextWave = (_gameSession.GetCurrent().Wave % WaveCounterWrap) + 1;
        var isBonusWave = _playField.WaveParams.IsEarnedBonusWave;
        NoteFamilySlotsLeftOver();

        IEnumerable<PlayerSlot> playerSlotsOnWave = [_gameSession.GetCurrent()];
        if (IsSimultaneous())
            playerSlotsOnWave = _gameSession.PlayerSlots;

        foreach (var playerSlot in playerSlotsOnWave)
        {
            RecordWaveOver(playerSlot);
            playerSlot.SavedWaveParams = null;

            if (isBonusWave)
                playerSlot.Statistics.WholeFamilyRescuesInARow = 0;
            else
                playerSlot.Wave = nextWave;
        }

        _gameEventHub.Raise(new GameEvent(GameEventKind.WaveCompleted, IntVector2.Zero));
        gameStateManager.TransitionTo(new WaveClearState(_gameStateParams, _gameSession));
    }

    /// <summary>
    ///     Records how a player did on the wave that has just ended. A special wave (port only) has no penalty for the family
    ///     members left behind, so it is recorded in its own way.
    /// </summary>
    /// <param name="playerSlot">The player.</param>
    private void RecordWaveOver(PlayerSlot playerSlot)
    {
        if (_playField.WaveParams.IsSpecialWave)
        {
            playerSlot.RecordSpecialWaveOver();
            return;
        }

        playerSlot.RecordFamilyOnField(_playField.FamilyCountAtStart, _playField.GetRescuedFamilyCount());
        playerSlot.RecordWaveCleared(_playField.PlayfieldEntities.FamilyList.AnyAlive());
    }

    /// <summary>Pauses the game or lets it go on, when the PAUSE control is pressed (port only, notes §101).</summary>
    /// <param name="snapshot">This tick's keyboard and gamepads.</param>
    /// <remarks>It is read while the game is paused too, or the key that paused it could never let it go on.</remarks>
    private void UpdatePause(InputSnapshot snapshot)
    {
        var isPauseHeld = _gameSession.ControlSettings.IsPauseHeld(snapshot.KeyboardState, snapshot.PlayerOneGamePadState, snapshot.PlayerTwoGamePadState);
        _pauseToggle.Tick(isPauseHeld);
    }

    /// <summary>Counts a tick of play. A tick spent paused is not counted.</summary>
    private void CountTick()
    {
        _ticks++;
    }

    /// <summary>
    ///     Counts down the message on the screen, if there is one, and says whether the field must wait for it.
    /// </summary>
    /// <returns>True when the field does not move on this tick.</returns>
    private bool IsWaitingOnMessage()
    {
        // "PLAYER n GAME OVER" is a WAIT in the ROM (NAP $60): the field behind it
        // is frozen and the next player's wave has not been built yet.
        if (_playerOutMessageTicks > 0)
        {
            _playerOutMessageTicks--;
            return true;
        }

        // "PLAYER n" is a wait too, and it comes before the wave is set up (ROM: NAP 115,PLS0B, then PLS0A), so the field does not start until it is over.
        if (!IsAnnouncingTurn())
            return false;

        _turnMessageTicks--;
        return true;
    }

    /// <summary>Says whether the skip-wave key has just been pressed by whoever is playing.</summary>
    /// <param name="keyboardState">This tick's keyboard.</param>
    private bool WasSkipWavePressed(KeyboardState keyboardState)
    {
        var playerInputState = _gameSession.GetCurrent().PlayerInputSource.Poll();
        var isAltHeld = keyboardState.IsAltHeld();
        return _skipWaveDetector.WasSkipWavePressed(playerInputState.SkipWaveHeld, isAltHeld);
    }

    /// <summary>The players who show a white "GAME OVER" where their score is just now, or null when none do.</summary>
    private HashSet<int>? GetPlayerNumbersShowingGameOver()
    {
        // Asked on every draw, and nearly always with no player out of the game.
        if (_playerOutTicks.Count == 0)
            return null;

        var playerNumbers = _playerOutTicks.Keys.Where(IsShowingGameOverInScore).ToHashSet();
        return playerNumbers.Count == 0 ? null : playerNumbers;
    }

    /// <summary>
    ///     Makes what the game over screens need: the screens that follow take the controls of whoever is playing now.
    /// </summary>
    private GameStateParams CreateGameOverParams()
    {
        return GameStateParams.CreateFrom(_gameSession, _textureSet, _highScorePages, _gameSession.GetCurrent().PlayerInputSource,
            _random, TimeProvider.System);
    }

    /// <summary>
    ///     Says whether a player of an EXTENDED game, one player or two taken in turns, has just lost their last life, so a
    ///     stretcher comes for them (port only, <see cref="LastLifeLostState" />). It is the tick the player is hit. A
    ///     player a brain has taken is not carried off: they become a prog.
    /// </summary>
    private bool IsLastLifeJustLostWithAStretcher()
    {
        var player = _playField.Player;
        return !IsSimultaneous()
               && _gameSettings.GameStyle == GameStyle.Extended
               && player.IsDying()
               && !player.IsBeingReprogrammed
               && !_gameSession.GetCurrent().HasLives();
    }

    /// <summary>Has the stretcher come for a player who has just lost their last life.</summary>
    /// <param name="gameStateManager">Moves the game on to the stretcher.</param>
    private void StartLastLifeLost(GameStateManager gameStateManager)
    {
        var lastLifeLostState = new LastLifeLostState(_textureSet, _gameSession, _playField, EndLastLifeLost);
        gameStateManager.TransitionTo(lastLifeLostState);
    }

    /// <summary>
    ///     The stretcher has carried off a player who lost their last life (<see cref="LastLifeLostState" />). Play comes
    ///     back here and the game goes on as after any player's last life: it is over if no one has a life left, and
    ///     otherwise the other player takes their turn.
    /// </summary>
    /// <param name="gameStateManager">Moves the game on.</param>
    private void EndLastLifeLost(GameStateManager gameStateManager)
    {
        gameStateManager.TransitionTo(this);
        HandlePlayerDeath(gameStateManager);
    }

    /// <summary>Says whether both players are on the field at once: a two-player simultaneous game.</summary>
    private bool IsSimultaneous()
    {
        return _gameSession.GameMode == GameMode.TwoPlayerSimultaneous;
    }

    /// <summary>
    ///     Notes which places in the family list still hold a family member, now that this field is over. The next
    ///     field's hulks pick what to stalk from them.
    /// </summary>
    /// <remarks>
    ///     Disassembly: the family list at <c>$B354</c> is not cleared when a wave or a life ends, only when the next
    ///     family is put on (<c>$0200</c>).
    /// </remarks>
    private void NoteFamilySlotsLeftOver()
    {
        _gameSession.FamilySlotsLeftOver = _playField.PlayfieldEntities.FamilyList.GetOccupiedSlots();
    }
}
