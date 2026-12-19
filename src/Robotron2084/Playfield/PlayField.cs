using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Collisions.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Models;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.Palette;
using Robotron2084.Playfield.LastLifeLost;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Playfield.WaveStart;
using Robotron2084.Session;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield;

// TODO: This class is a God class. It needs split up.

/// <summary>
///     The playfield is where one wave of the game is played. It holds the player, the robots and the family, and it is in
///     charge of them.
///     The game runs in ticks. A tick is one step of the game's clock, and there are 60 of them every second. MonoGame,
///     the toolkit the game is built with, keeps the clock and runs <see cref="RobotronGame" /> once for each tick.
///     On each tick the playfield calls <see cref="IEntity.Update" /> on every character on the field, and then checks
///     what has touched what.
///     It does not invoke the Update method during the short freeze after the player dies, or one that is still appearing
///     at the start of a wave.
///     A beat is a character's own turn to think and move. The playfield does not decide when a beat happens. It only
///     calls <c>Update</c>, and each character works out for itself whether this tick is one of its beats.
///     So a tick belongs to the playfield, and a beat belongs to a character. Ticks come at a steady rate. Beats come less
///     often, so each kind of character has its own pace.
/// </summary>
/// <remarks>
///     The field coordinates; the rules live elsewhere. What is on the field is in <see cref="PlayfieldEntities" />, how each
///     kind is put there at the start of a wave is its <see cref="IWaveSpawner" />, and what touches what is worked out by
///     the entities themselves, which only report it; the field calls their checks in the arcade's order and responds to
///     each report (<see cref="CollisionResponder" />). Whether two things are touching is the <see cref="IContactTest" />
///     the field is given, which every entity is built with.
///     Each tick, in order: the freeze after the player's death, the start of the wave, the grunts' speed-up, the robots'
///     and the player's appear, the wall,
///     the player and the lasers, every list of entities, the collision checks, then the dead are taken out.
///     <para>
///         Where a tick comes from: MonoGame's fixed time step, which <see cref="RobotronGame" /> switches on and leaves
///         at MonoGame's own rate of 60 updates a second.
///         MonoGame calls <c>RobotronGame.Update</c>, which passes the tick to
///         <see cref="States.GameStateManager.Update" /> and so to the current state
///         (<see cref="States.Gameplay.PlayingState" /> or <see cref="States.Attract.AttractState" />),
///         which calls <see cref="Update" />.
///         The field then calls each entity's <see cref="IEntity.Update" />,
///         through <see cref="PlayfieldEntities.UpdateAll" /> and <see cref="IEntityUpdateAndDraw.UpdateEntity" />. What an entity does with a tick
///         is the entity's own business, and is described on the entity (CMT-16).
///     </para>
/// </remarks>
public sealed class PlayField : IRobotFreeze, IEntityUpdateAndDraw, IWallDoorEvents, IDoorwayEvents 
{
    /// <summary>The start of the wave: the robots and the players appearing, then the moment the game goes live.</summary>
    private readonly WaveStartSequence _waveStartSequence;

    /// <summary>True once the field has announced that the wave has started.</summary>
    private bool _hasRaisedWaveStarted;

    /// <summary>Brings the robots on to the field one at a time at the start of the wave.</summary>
    private readonly WaveMaterialisation _waveMaterialisation;

    /// <summary>Ticks left of the freeze that follows the player's death.</summary>
    private int _hitStopTicksRemaining;

    /// <summary>Works out what the field does about each thing a collision check reports.</summary>
    private readonly CollisionResponder _collisionResponder;

    /// <summary>Every player on the field, player 1 first: one, or two in a simultaneous game.</summary>
    private readonly PlayerList _players = [];

    /// <summary>
    ///     One state for each player on the field, player 1's first: their lasers, score, controls and where they come
    ///     back to.
    /// </summary>
    private readonly List<PlayerState> _playerStates = [];

    /// <summary>The flashes the players' lasers leave where they hit the wall.</summary>
    private readonly LaserWallFlares _laserWallFlares = new();

    /// <summary>Whether a brain that touches a player takes them, to turn them into a prog (notes §158).</summary>
    private readonly PlayerProgRule _playerProgRule;

    /// <summary>True when the field started with at least one family member on it.</summary>
    private readonly bool _hadFamilyAtStart;

    /// <summary>True once either player has rescued a family member on this field.</summary>
    private bool _isAnyFamilyMemberRescued;

    /// <summary>Puts robots and shots on the field after the wave has started.</summary>
    private readonly MidWaveSpawner _midWaveSpawner;

    /// <summary>Speeds the grunts up as the wave goes on.</summary>
    private readonly GruntSpeedProgression _gruntSpeedProgression;

    /// <summary>The Gorfs that are to come back to drop the grunts a Gorf that was shot did not drop.</summary>
    private readonly List<GorfReturn> _gorfReturns = [];

    /// <summary>Says a Gorf's line. Tests replace it.</summary>
    private Action<GorfLine> _gorfLineSayer = static gorfLine => Speech.SayGorf(gorfLine);

    /// <summary>
    ///     How many shells the tanks have fired this wave, less the ones the player has shot. A shell that fizzles out is
    ///     never taken off, so the tanks stop firing once the limit is reached (notes §53).
    /// </summary>
    private int _shellsFiredThisWave;

    /// <summary>True when a fizzled shell stays on the wave's shell count, as in the arcade.</summary>
    private readonly bool _tankShellBugEnabled;

    /// <summary>The doors in the walls (notes §157).</summary>
    private readonly WallDoors _wallDoors;

    /// <summary>When the robots held back are let in through the doors, and through which walls (notes §157).</summary>
    private readonly DoorwayReleaseSchedule _doorwayReleaseSchedule;

    /// <summary>What comes through a door in the wall once it has opened (notes §157).</summary>
    private readonly IDoorwaySpawnStrategy _doorwaySpawnStrategy;

    /// <summary>True once the wall has been taken away (<see cref="RemoveWall" />), so it is no longer drawn.</summary>
    private bool _isWallRemoved;

    /// <summary>Makes the field for one wave and puts everything on it.</summary>
    /// <param name="entityParams">What every entity on the playfield shares: the sprites, where events are announced, the random source and how touching is tested.</param>
    /// <param name="waveStart">The wave's numbers, which arcade bugs it keeps, and what the last wave left.</param>
    /// <param name="players">Who is on the playfield: the first player, a second if there is one, and whether they can be killed.</param>
    /// <param name="display">Where the wall is and the colours it is drawn in.</param>
    public PlayField(EntityParams entityParams, WaveStartParams waveStart, PlayfieldPlayersParams players, PlayfieldDisplayParams display)
    {
        ArgumentNullException.ThrowIfNull(entityParams);
        ArgumentNullException.ThrowIfNull(waveStart);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(display);

        PlayfieldEntities = new PlayfieldEntities(this);

        var waveParams = waveStart.WaveParams;
        var random = entityParams.Random;
        var innerBounds = display.InnerBounds;

        EntityParams = entityParams;
        GameEvents = entityParams.GameEvents;
        TextureSet = entityParams.TextureSet;
        WaveParams = waveParams;
        GamePalette = display.GamePalette;
        _tankShellBugEnabled = waveStart.ArcadeBugs.TankShellBugEnabled;
        _gruntSpeedProgression = new GruntSpeedProgression(waveParams.GruntSpeedFloor);
        _waveMaterialisation = new WaveMaterialisation(random, waveParams.BrainCount > 0);
        _midWaveSpawner = new MidWaveSpawner(this, PlayfieldEntities, random);
        _doorwaySpawnStrategy = new ReserveDoorwaySpawnStrategy(this, waveParams, random, this);
        _collisionResponder = new CollisionResponder(this);
        PlayfieldWall = new PlayfieldWall(innerBounds, display.WallColourCycle);

        IntVector2 playerStart = new(innerBounds.X + (innerBounds.Width / 2), innerBounds.Y + (innerBounds.Height / 2));
        AddPlayerStates(playerStart, players);
        _playerProgRule = new PlayerProgRule(players.PlayerProgChance, random);
        _wallDoors = new WallDoors(innerBounds, this);
        _doorwayReleaseSchedule = new DoorwayReleaseSchedule(innerBounds, random, waveParams.Openings);

        // Each kind's spawner is in its registry row, so a new kind needs no edit here (notes §119).
        var waveSpawnParams = new WaveSpawnParams(this, PlayfieldEntities, new SpawnPlacement(random, innerBounds), random,
            playerStart, waveStart.FamilySlotsLeftOver ?? []);
        foreach (var enemyKindRow in EnemyKinds.All)
            enemyKindRow.Spawn?.Spawn(waveSpawnParams);

        // The family is put on last, after every robot (ROM HUMSTV).
        new FamilyWaveSpawner().Spawn(waveSpawnParams);
        _hadFamilyAtStart = PlayfieldEntities.FamilyList.AnyAlive();

        // The robots on the arcade's robot list are brought on in the order its appear loop meets them (ROM: RRG23.ASM APPEAR).
        IEntity[] robotsInAppearOrder = [.. GetRobotsInAppearOrder()];
        foreach (var robot in robotsInAppearOrder)
            _waveMaterialisation.Queue(robot);

        _waveStartSequence = new WaveStartSequence(robotsInAppearOrder.Length, waveParams.BrainCount > 0);

        // With the bug switched off, each brain picks again now that there is a family to pick from.
        if (!waveStart.ArcadeBugs.BrainsChaseMikeyBugEnabled)
            PlayfieldEntities.Brains.RetargetAll(PlayfieldEntities.FamilyList);
    }

    /// <summary>Player 1, who is on every field. In a two-player simultaneous game, <see cref="Players" /> holds both.</summary>
    public Player Player => _playerStates[0].Player;

    /// <summary>Player 1's lasers in flight.</summary>
    public LaserSlots PlayerLaserSlots => _playerStates[0].LaserSlots;

    /// <summary>Every player on the field, player 1 first: one, or two in a two-player simultaneous game.</summary>
    public PlayerList Players => _players;

    /// <summary>
    ///     How many family members player 1 has rescued so far on this wave. Every wave starts at none. In a two-player
    ///     simultaneous game each player has their own count, which starts again when they come back after a death.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>PLINIT</c>, which clears <c>SAVCNT</c> as each wave
    ///             starts.
    ///         </item>
    ///         <item>Disassembly: <c>number_of_family_members_saved</c> ($988D).</item>
    ///     </list>
    /// </remarks>
    public int RescuesThisLife => _playerStates[0].RescuesThisLife;

    /// <summary>Player 1's score board.</summary>
    public ScoreBoard ScoreBoard => _playerStates[0].ScoreBoard;

    /// <summary>The wall round the playfield.</summary>
    public PlayfieldWall PlayfieldWall { get; }

    /// <summary>The wave's numbers: how many of each kind, and how fast.</summary>
    public WaveParams WaveParams { get; }

    /// <summary>Everything on the field apart from the player, kind by kind.</summary>
    internal PlayfieldEntities PlayfieldEntities { get; }

    /// <summary>What every entity this field builds shares with the rest of the game: sprites, where it announces events, and random numbers.</summary>
    internal EntityParams EntityParams { get; }

    /// <summary>Where the player and the field's entities announce what happens to them.</summary>
    internal IGameEvents GameEvents { get; }

    /// <summary>The live palette, or null in a test. The player's death fade writes to it (notes §66).</summary>
    internal GamePalette? GamePalette { get; }

    /// <summary>The texture set this field's entities are built and drawn with — the field owns it because it builds them.</summary>
    internal TextureSet TextureSet { get; }

    /// <summary>Moves the whole field on by one tick.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void Update(GameTime gameTime)
    {
        // Hit-stop: everything else pauses this tick; Draw still
        // runs against the frozen state (brief freeze-frame on player death).
        if (_hitStopTicksRemaining > 0)
        {
            _hitStopTicksRemaining--;
            return;
        }

        RaiseWaveStartedOnce();
        _waveStartSequence.Update();

        // The arcade times the grunt speed checks from when the game goes live (ROM: RRG23.ASM PLS2, CLR STATUS).
        if (IsLive())
            _gruntSpeedProgression.Update(PlayfieldEntities.Grunts, _waveStartSequence.GetLiveClockUnitsThisTick());

        if (_waveStartSequence.HasJustGoneLive())
            TellRobotsTheGameIsLive();

        _waveMaterialisation.Advance(PlayfieldEntities, PlayfieldWall.PlayfieldBounds);

        // A player taken out of play (out of lives in a simultaneous game) does not appear.
        foreach (var playerState in _playerStates.Where(playerState => !playerState.Player.IsDead()))
            playerState.Appear.Update(_waveStartSequence, playerState.Player, PlayfieldEntities, StripClip.CreateFromPortPixels(PlayfieldWall.PlayfieldBounds));

        _laserWallFlares.Update();

        PlayfieldWall.Update(gameTime);
        if (!RobotsFrozen())
        {
            LetGorfsReturn();
            _wallDoors.Update();
            _doorwaySpawnStrategy.Update();
            ReleaseHeldBackRobotsWhenDue();
        }

        foreach (var playerState in _playerStates)
        {
            playerState.Player.Update(gameTime, this);
            // RRG23 LSPROC asks for LASSND as each laser starts (R5 $3221).
            if (playerState.Player.FiredLaserThisUpdate)
                PlaySoundFrom(SoundTables.PlayerLaser, playerState.Player.GetBounds());
            playerState.LaserSlots.Update(gameTime, this);
        }

        BringBackDeadPlayers();

        PlayfieldEntities.UpdateAll(gameTime);
        PlayShellReboundSounds();
        PlayGruntMovementSound();
        ResolveCollisions();

        // Prune: remove Dead entries from every list (pruning = count decrement, spec).
        PlayfieldEntities.PruneDead();
    }

    /// <summary>Draws the field: the wall, then everything on it from the back to the front, with the player last.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        // 1. Wall.
        DrawWall(spriteBatch);

        // 1b. Laser-vs-wall flares (RRG23 LASDIE): painted OVER the wall, exactly as the ROM writes those pixels. They go with the wall.
        if (!_isWallRemoved)
            _laserWallFlares.Draw(spriteBatch, TextureSet, WaveParams.WaveNumber);

        // 2-4. The electrodes, the family and their markers, then the robots — one loop over the field's draw order.
        PlayfieldEntities.DrawBehindShots(spriteBatch);
        _waveMaterialisation.DrawTransport(spriteBatch, TextureSet);

        // 5. Player lasers.
        foreach (var playerState in _playerStates)
            playerState.LaserSlots.Draw(spriteBatch);

        // 6-7b. The enemy shots, then the explosions and the bursts — over the shots, under the player.
        PlayfieldEntities.DrawInFrontOfShots(spriteBatch);

        // 8. Player — ALWAYS last (spec states this explicitly twice). Its own sprite is not drawn until the game is live;
        //    before that only the strips of its appear effect are (ROM: STATUS bit 4, "PLAYER OUTPUT", held until PLS2; RRS22.ASM PLA0).
        if (!IsPlayerVisible())
            return;

        foreach (var playerState in _playerStates)
            playerState.Player.Draw(spriteBatch);
    }

    /// <summary>
    ///     Draws the wall round the playfield and nothing else. It is what is on the screen, with the scores, while the
    ///     arcade shows whose turn it is before it sets a wave up.
    /// </summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>GTWCOL</c>, which picks the wall's colour for the wave
    ///             (<c>WALCOL</c>), and <c>BORDER</c>, which <c>TDISP</c> calls.
    ///         </item>
    ///         <item>
    ///             Disassembly: <c>SET_BORDER_WALL_COLOUR</c> ($2A21), which sets <c>current_wall_colour</c> ($988F), and <c>DRAW_BORDER_WALLS</c> ($3526). The placeholder <see cref="WallColourCycle" /> is only
    ///             used when there is no live palette, which is in a test.
    ///         </item>
    ///     </list>
    ///     Nothing is drawn once the wall has been taken away (<see cref="RemoveWall" />).
    /// </remarks>
    public void DrawWall(SpriteBatch spriteBatch)
    {
        if (_isWallRemoved)
            return;

        PlayfieldWall.Draw(spriteBatch, TextureSet.WallPixelTexture,
            GamePalette?.GetColour(WavePaletteTables.GetWallPaletteIndex(WaveParams.WaveNumber)), _wallDoors.Doors);
    }

    /// <summary>Kills player 1.</summary>
    public void KillPlayer()
    {
        KillPlayer(Player);
    }

    /// <summary>Kills one of the players.</summary>
    /// <param name="player">The player to kill.</param>
    public void KillPlayer(Player player)
    {
        player.Kill();
    }

    /// <summary>
    ///     Starts the end of an EXTENDED game played one player at a time whose last life has just been lost (port only). The player is taken
    ///     off the field, with no death animation, and every laser, enemy shot, skull and rescue bonus marker goes. Whoever
    ///     runs the end draws the dead player in the player's place.
    /// </summary>
    public void BeginLastLifeLost()
    {
        Player.TakeOutOfPlay();
        foreach (var playerState in _playerStates)
            foreach (var laser in playerState.LaserSlots.GetActiveLasers().ToList())
                laser.Kill();

        PlayfieldEntities.RemoveShotsAndMarkers();
    }

    /// <summary>Turns every robot and family member on the field to look at a point, each the way <see cref="LookWay" /> picks for it.</summary>
    /// <param name="point">What they look at: the dead player.</param>
    public void TurnRunnersToFace(Point point)
    {
        foreach (var runner in PlayfieldEntities.GetAliveRunners())
            runner.Face(LookWay.Get(runner.GetBounds().Center, point));
    }

    /// <summary>Tells every robot and family member on the field to run off the screen, each the way <see cref="RunOffWay" /> picks for it.</summary>
    public void SendRunnersOff()
    {
        foreach (var runner in PlayfieldEntities.GetAliveRunners())
            runner.RunOff(RunOffWay.Get(runner.GetBounds(), PlayfieldWall.PlayfieldBounds));
    }

    /// <summary>
    ///     Moves the field on by one tick after the last life is lost (<see cref="BeginLastLifeLost" />): the runners run, once
    ///     they have been told to, and the explosions and score bursts that are going finish. Nothing else moves, and
    ///     nothing can be hit.
    /// </summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void UpdateAfterLastLifeLost(GameTime gameTime)
    {
        foreach (var runner in PlayfieldEntities.GetAliveRunners())
            runner.UpdateRunningOff();

        PlayfieldEntities.UpdateExplosionsAndBursts(gameTime);
        PlayfieldEntities.PruneDead();
    }

    /// <summary>Says whether every robot and family member has run right off the screen.</summary>
    public bool AreRunnersOffScreen()
    {
        var screen = new Rectangle(0, 0, ScreenSize.Width, ScreenSize.Height);
        return PlayfieldEntities.GetAliveRunners().All(runner => !runner.GetBounds().Intersects(screen));
    }

    /// <summary>Takes the wall away, and the electrodes with it. The wall is not drawn after this.</summary>
    public void RemoveWall()
    {
        _isWallRemoved = true;
        PlayfieldEntities.Electrodes.Clear();
    }

    /// <summary>Says whether the player is alive, and so can move, shoot and be hit.</summary>
    public bool IsPlayerAlive()
    {
        return Player.IsAlive();
    }

    /// <summary>Says whether the player has finished dying.</summary>
    public bool IsPlayerDead()
    {
        return Player.IsDead();
    }

    /// <summary>Where player 1's top-left corner is.</summary>
    public IntVector2 GetPlayerPosition()
    {
        return Player.Position;
    }

    /// <summary>
    ///     Gets where the player that a robot at <paramref name="from" /> goes for is: the nearest living player. With one
    ///     player on the field it is always that player, alive or not, as in the arcade.
    /// </summary>
    /// <param name="from">Where the robot is.</param>
    /// <returns>The player's top-left corner.</returns>
    /// <remarks>Port only, for the two-player simultaneous game: each robot goes for whichever player is nearer.</remarks>
    public IntVector2 GetNearestPlayerPosition(IntVector2 from)
    {
        if (_playerStates.Count == 1)
            return Player.Position;

        var candidates = GetAlivePlayers();
        if (candidates.Count == 0)
            candidates = _players;

        return candidates.GetNearestPlayers(from)[0].Position;
    }

    /// <summary>
    ///     Gets where the nearest living player is, leaving one player out: the one a prog used to be, so that it goes for
    ///     the other (port only, notes §158). With no other player alive, or none to leave out, it is
    ///     <see cref="GetNearestPlayerPosition(IntVector2)" />.
    /// </summary>
    /// <param name="from">Where the robot is.</param>
    /// <param name="playerLeftOut">The player not to go for, or null.</param>
    /// <returns>The player's top-left corner.</returns>
    public IntVector2 GetNearestPlayerPosition(IntVector2 from, Player? playerLeftOut)
    {
        if (playerLeftOut is null)
            return GetNearestPlayerPosition(from);

        PlayerList others = _players.GetAlivePlayersExcept(playerLeftOut);
        if (others.Count == 0)
            return GetNearestPlayerPosition(from);

        return others.GetNearestPlayers(from)[0].Position;
    }

    /// <summary>Makes every player invincible or not, for testing (the developer key).</summary>
    /// <param name="isInvincible">True to make the players invincible.</param>
    public void ApplyDeveloperInvincibility(bool isInvincible)
    {
        foreach (var player in _players)
            player.InvincibleForTesting = isInvincible;
    }

    /// <summary>Lists the players who are alive, and so can move, shoot, rescue and be hit.</summary>
    public PlayerList GetAlivePlayers()
    {
        return _players.GetAlivePlayers();
    }

    /// <summary>Lists the players who can be killed just now: alive, and not protected.</summary>
    public PlayerList GetPlayersThatCanBeHurt()
    {
        return _players.GetPlayersThatCanBeHurt();
    }

    /// <summary>Lists every player's lasers that are in flight.</summary>
    public IEnumerable<PlayerLaser> GetActiveLasers()
    {
        return _playerStates.SelectMany(playerState => playerState.LaserSlots.GetActiveLasers());
    }

    /// <summary>
    ///     True while the robots must stand still: until the game goes live at the start of the wave, and while the
    ///     player is dying. In a two-player simultaneous game a death does not stop the robots, since the other player
    ///     plays on.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: each robot's routine waits for <c>STATUS</c> to clear (<c>RRP8.ASM</c>
    ///             <c>ROBOT</c>, <c>RRH11.ASM</c> <c>HULK</c>).
    ///         </item>
    ///         <item>Disassembly: the status byte at <c>$59</c>.</item>
    ///     </list>
    /// </remarks>
    public bool RobotsFrozen()
    {
        return !IsLive() || (_playerStates.Count == 1 && Player.IsDying());
    }

    /// <summary>
    ///     Says whether the game is live: the start of the wave is over, so the player can move and fire, things can
    ///     touch the player, and the robots act.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>PLS2</c>, <c>CLR STATUS</c>.</item>
    ///         <item>Disassembly: <c>$289A</c>.</item>
    ///     </list>
    /// </remarks>
    public bool IsLive()
    {
        return _waveStartSequence.IsLive();
    }

    /// <summary>
    ///     Says whether the wave is won: every enemy who must die is gone (<see cref="PlayfieldEntities.AreEnemiesWhoMustDieGone" />). A wave
    ///     with doors in its walls is not won until every robot it held back has come in and every door has shut (notes §157).
    /// </summary>
    public bool IsWaveCleared()
    {
        var isNoGorfToReturn = _gorfReturns.Count == 0;
        var areDoorsDone = _doorwaySpawnStrategy.CountRobotsWaiting() == 0 && _wallDoors.Doors.Count == 0;
        return PlayfieldEntities.AreEnemiesWhoMustDieGone() && isNoGorfToReturn && areDoorsDone;
    }

    /// <summary>Gets the wave the next life starts with: this wave, with only what is still on the field.</summary>
    /// <returns>The wave's parameters with the counts of what is left.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>PLEND</c> (from <c>PLEND1</c>), <c>PLSAV</c> and <c>PLRES</c>
    ///         </item>
    ///         <item>Disassembly: the player-death routine and the player save and restore routines it calls</item>
    ///     </list>
    ///     <para>
    ///         A robot or a family member that was killed, or rescued, stays gone. What is left is counted as the arcade
    ///         counts it: a thing that has begun to die is already off the count, and a family member in a brain's hold
    ///         has already gone. Enforcers do not carry over; they turn back into spheroids. The speed floor goes back to
    ///         the wave's own, and the grunts keep the speed limit they had reached, raised to that floor if it is lower
    ///         (notes §134). The robots still waiting to come through the doors, even those a door had taken, are held back
    ///         again (notes §157).
    ///     </para>
    /// </remarks>
    public WaveParams GetWaveParamsForNextLife()
    {
        var gruntMoveInterval = PlayfieldEntities.Grunts.GetFastestMoveInterval(WaveParams.GruntMoveDelay);

        return WaveParams with
        {
            GruntCount = PlayfieldEntities.Grunts.CountAlive(),
            BerzerkRobotCount = PlayfieldEntities.BerzerkRobots.CountAlive(),
            ElectrodeCount = PlayfieldEntities.Electrodes.CountAlive(),
            MikeyCount = PlayfieldEntities.FamilyList.CountGraspable(FamilyMemberKind.Mikey),
            MommyCount = PlayfieldEntities.FamilyList.CountGraspable(FamilyMemberKind.Mommy),
            DaddyCount = PlayfieldEntities.FamilyList.CountGraspable(FamilyMemberKind.Daddy),
            HulkCount = PlayfieldEntities.Hulks.CountAlive(),
            BrainCount = PlayfieldEntities.Brains.CountAlive(),
            SpheroidCount = PlayfieldEntities.Spheroids.CountForNextLife(PlayfieldEntities.Enforcers.CountAlive(), WaveParams.SpheroidCount),
            QuarkCount = PlayfieldEntities.Quarks.CountAlive(),
            TankCount = PlayfieldEntities.Tanks.CountAlive(),
            GruntReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Grunt),
            SpheroidReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Spheroid),
            QuarkReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Quark),
            TankReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.Tank),
            BerzerkRobotReserveCount = _doorwaySpawnStrategy.CountRobotsWaiting(EnemyKind.BerzerkRobot),
            GruntMoveDelay = Math.Max(gruntMoveInterval, WaveParams.GruntSpeedFloor)
        };
    }

    /// <summary>Says whether the field started with a family on it.</summary>
    public bool HadFamilyAtStart()
    {
        return _hadFamilyAtStart;
    }

    /// <summary>Says whether either player has rescued a family member on this field.</summary>
    public bool IsAnyFamilyMemberRescued()
    {
        return _isAnyFamilyMemberRescued;
    }

    /// <summary>The inside of the wall, in port pixels.</summary>
    public Rectangle GetPlayfieldBounds()
    {
        return PlayfieldWall.PlayfieldBounds;
    }

    /// <summary>Says whether a box touches the wall.</summary>
    /// <param name="bounds">The box to test, in port pixels.</param>
    public bool HitsWall(Rectangle bounds)
    {
        return PlayfieldWall.Intersects(bounds);
    }

    /// <summary>Gorf drops a grunt, which falls to the ground.</summary>
    /// <param name="from">Where the grunt starts.</param>
    /// <param name="landing">Where it ends up standing.</param>
    public void SpawnGrunt(IntVector2 from, IntVector2 landing)
    {
        _midWaveSpawner.SpawnGrunt(from, landing);
    }

    /// <summary>Says whether a spheroid may drop another enforcer: there may be eight at most.</summary>
    /// <remarks>Original source: <c>ENFCNT</c> (notes §11).</remarks>
    public bool CanDropEnforcer()
    {
        return PlayfieldEntities.Enforcers.CountOnPlayfield() < SpawnTuning.MaxEnforcers;
    }

    /// <summary>A spheroid drops an enforcer.</summary>
    /// <param name="position">Where the enforcer grows.</param>
    public void SpawnEnforcer(IntVector2 position)
    {
        _midWaveSpawner.SpawnEnforcer(position);
    }

    /// <summary>An enforcer fires a spark at the player.</summary>
    /// <param name="origin">Where the spark starts.</param>
    /// <param name="playerPosition">Where the player is.</param>
    public void SpawnSpark(IntVector2 origin, IntVector2 playerPosition)
    {
        _midWaveSpawner.SpawnSpark(origin, playerPosition);
    }

    /// <summary>Says whether a quark may drop another tank: there may be twenty at most.</summary>
    /// <remarks>Original source: <c>TNKCNT</c> (notes §11).</remarks>
    public bool CanDropTank()
    {
        return PlayfieldEntities.Tanks.CountOnPlayfield() < SpawnTuning.MaxTanks;
    }

    /// <summary>A quark drops a tank, which is kept inside the playfield.</summary>
    /// <param name="position">Where the quark is.</param>
    /// <returns>The new tank.</returns>
    public Tank SpawnTank(IntVector2 position)
    {
        return _midWaveSpawner.SpawnTank(position);
    }

    /// <summary>
    ///     Says whether a tank may fire another shell: there must be room for it on the screen, and the wave's count of
    ///     shells must not be used up.
    /// </summary>
    /// <remarks>
    ///     The limit on the screen (<see cref="TankShellTuning.MaxActiveShells" />) is not the arcade's: do not revert without
    ///     asking (notes §163).
    ///     The wave's count is the arcade's. Original source: <c>RRTK4.ASM</c> <c>TNKFIR</c>, <c>SHLCNT</c>. The ROM stops
    ///     only when the count is higher than the limit (<c>LBHI</c>), so a count equal to it still fires.
    ///     With the tank shell bug switched off, only the shells on the screen count, so the limit on the screen is the only
    ///     one.
    /// </remarks>
    public bool CanFireShell()
    {
        if (PlayfieldEntities.TankShells.CountAlive() >= TankShellTuning.MaxActiveShells)
            return false;

        return !_tankShellBugEnabled || _shellsFiredThisWave <= SpawnTuning.MaxShellCount;
    }

    /// <summary>A tank fires a shell.</summary>
    /// <param name="origin">The tank's top-left corner.</param>
    public void SpawnTankShell(IntVector2 origin)
    {
        _midWaveSpawner.SpawnTankShell(origin);
    }

    /// <summary>Says whether a brain may fire another cruise missile.</summary>
    /// <remarks>Original source: <c>RRB10.ASM</c> <c>BRNSHT</c>, <c>BCMCNT</c>.</remarks>
    public bool CanFireCruiseMissile()
    {
        return PlayfieldEntities.CruiseMissiles.CountOnPlayfield() < CruiseMissileTuning.Max;
    }

    /// <summary>A brain fires a cruise missile at the player.</summary>
    /// <param name="origin">Where the missile starts.</param>
    public void SpawnCruiseMissile(IntVector2 origin)
    {
        _midWaveSpawner.SpawnCruiseMissile(origin);
    }

    /// <summary>A brain's touch turns a family member into a prog where they stand.</summary>
    /// <param name="position">Where the family member stood.</param>
    /// <param name="kind">Which family member it was.</param>
    public void SpawnProg(IntVector2 position, FamilyMemberKind kind)
    {
        _midWaveSpawner.SpawnProg(position, kind);
    }

    /// <summary>Has one of Gorf's lines said, on the speech voice that nothing on the sound board can cut off (port only, notes §153).</summary>
    /// <param name="gorfLine">The line.</param>
    public void SayGorfLine(GorfLine gorfLine)
    {
        _gorfLineSayer(gorfLine);
    }

    /// <summary>Adds to player 1's score, and gives them a spare life with its sound if the score has earned one.</summary>
    /// <param name="value">The points to add.</param>
    /// <remarks>Disassembly: the score routine at <c>$DBF9</c>.</remarks>
    internal void AwardScore(int value)
    {
        AwardScore(Player, value);
    }

    /// <summary>Adds to a player's score, and gives them a spare life with its sound if the score has earned one.</summary>
    /// <param name="player">The player who scored.</param>
    /// <param name="value">The points to add.</param>
    /// <remarks>Disassembly: the score routine at <c>$DBF9</c>.</remarks>
    internal void AwardScore(Player player, int value)
    {
        _gruntSpeedProgression.NoteScore();
        if (GetPlayerState(player).ScoreBoard.Add(value))
        {
            player.AddLife();
            Sound.Play(SoundTables.Replay);
        }
    }

    /// <summary>Adds a rescue's bonus to a player's score, and gives them a spare life if it earns one.</summary>
    /// <param name="player">The player who made the rescue.</param>
    /// <param name="rescues">How many family members they have now rescued this life.</param>
    internal void AwardRescueBonus(Player player, int rescues)
    {
        _gruntSpeedProgression.NoteScore();
        if (GetPlayerState(player).ScoreBoard.Add(ScoreValues.RescueBonus(rescues)))
            player.AddLife();
    }

    /// <summary>Counts one more family member rescued by player 1 this life.</summary>
    /// <returns>How many player 1 has now rescued this life.</returns>
    /// <remarks>Original source: <c>SAVCNT</c>.</remarks>
    internal int CountRescuedFamilyMembers()
    {
        return CountRescuedFamilyMembers(Player);
    }

    /// <summary>Counts one more family member rescued by a player this life.</summary>
    /// <param name="player">The player who made the rescue.</param>
    /// <returns>How many that player has now rescued this life.</returns>
    /// <remarks>Original source: <c>SAVCNT</c>; here each player has their own.</remarks>
    internal int CountRescuedFamilyMembers(Player player)
    {
        _isAnyFamilyMemberRescued = true;
        return ++GetPlayerState(player).RescuesThisLife;
    }

    /// <summary>Shows the bonus for the latest rescue where the family member stood.</summary>
    /// <param name="position">Where the family member stood.</param>
    /// <param name="rescues">How many family members the rescuer has now rescued this life, which picks the bonus.</param>
    internal void ShowRescueBonus(IntVector2 position, int rescues)
    {
        PlayfieldEntities.RescueBonusMarkers.Add(new RescueBonusMarker(TextureSet, position, rescues));
    }

    /// <summary>
    ///     Ends a player's death fade. The fade's palette index gets its own colour changes back, unless another player's
    ///     fade is still using it.
    /// </summary>
    /// <param name="player">The player whose fade is over.</param>
    internal void EndDeathFade(Player player)
    {
        if (!_players.HasAnotherInDeathFade(player))
            GamePalette?.ResumePaletteIndex(PlayerTuning.PlayerDeathFadePaletteIndex);
    }

    /// <summary>Fires one of a player's lasers, if one of their three slots is free.</summary>
    /// <param name="player">The player firing.</param>
    /// <param name="position">Where the laser starts.</param>
    /// <param name="direction">The way it flies.</param>
    /// <returns>True when a laser was fired.</returns>
    internal bool TryFirePlayerLaser(Player player, IntVector2 position, Direction8 direction)
    {
        var laserSlots = GetPlayerState(player).LaserSlots;
        if (!laserSlots.HasFreeSlot())
            return false;

        laserSlots.Fire(position, direction);
        return true;
    }

    /// <summary>Gets the player whose laser it is.</summary>
    /// <param name="laser">A laser in flight.</param>
    /// <returns>The player who fired it.</returns>
    internal Player GetLaserOwner(PlayerLaser laser)
    {
        return _playerStates.First(playerState => playerState.OwnsLaser(laser)).Player;
    }

    /// <summary>Gets where a player's moves come from.</summary>
    /// <param name="player">The player.</param>
    internal IPlayerInputSource GetPlayerInputSource(Player player)
    {
        return GetPlayerState(player).PlayerInputSource;
    }

    /// <summary>Says whether the player's own sprite is drawn. It is not until the game is live.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRS22.ASM</c> <c>PLA0</c>, <c>BITA #$10</c>, with <c>STATUS</c> held at
    ///             <c>$19</c> until <c>PLS2</c>.
    ///         </item>
    ///         <item>Disassembly: the status byte at <c>$59</c>.</item>
    ///     </list>
    /// </remarks>
    internal bool IsPlayerVisible()
    {
        return IsLive();
    }

    /// <summary>
    ///     A brain has touched a player: in a two-player simultaneous game it may take them, to turn them into a prog,
    ///     instead of killing them (port only, notes §158).
    /// </summary>
    /// <param name="brain">The brain.</param>
    /// <param name="player">The player it touched.</param>
    /// <returns>True when the brain took the player. Otherwise nothing has happened, and the player is to be killed.</returns>
    internal bool TryLetBrainTakePlayer(Brain brain, Player player)
    {
        if (!_playerProgRule.DoesBrainTakePlayer(brain, player, _players))
            return false;

        brain.BeginReprogramming(player, GetPlayfieldBounds());
        GetPlayerState(player).WasTakenByBrain = true;
        return true;
    }

    /// <summary>
    ///     The other player has shot a player a brain was holding (port only, notes §158): the brain lets go, and the player
    ///     is lost where they stood, leaving a skull. They play no death animation.
    /// </summary>
    /// <param name="player">The player the brain held.</param>
    internal void KillHeldPlayer(Player player)
    {
        PlayfieldEntities.Brains.FindHolding(player)?.ReleaseVictim();
        player.FinishReprogramming();
        LeaveSkull(player.Position);
        PlaySoundFrom(SoundTables.KillAHuman, player.GetBounds());
    }

    /// <summary>The death of a robot that plays its OWN burst instead of the strip explosion (notes §64).</summary>
    /// <param name="targetEntity">The robot being killed.</param>
    /// <param name="scoreBurst">The burst its kind's row built from it.</param>
    internal void KillWithScoreBurst(IEntity targetEntity, ScoreBurst scoreBurst)
    {
        targetEntity.GetAs<IRemovable>().Kill();
        PlayfieldEntities.ScoreBursts.Add(scoreBurst);
    }

    /// <summary>Kills a robot and shatters its sprite into strips. Each kind's row calls this, and each row has its own sound.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRDX2.ASM</c> <c>NWCENT</c>, which puts the explosion at the sprite's
    ///             middle (notes §73).
    ///         </item>
    ///         <item>Disassembly: <c>MAKE_ENEMY_EXPLODE</c> ($5C1F).</item>
    ///     </list>
    /// </remarks>
    /// <param name="targetEntity">The robot being killed.</param>
    /// <param name="direction">The laser's direction, which picks the explosion's axis and lean.</param>
    internal void KillWithStripExplosion(IEntity targetEntity, Direction8 direction)
    {
        targetEntity.GetAs<IRemovable>().Kill();
        if (targetEntity is IExplodable explodable)
            SpawnExplosion(explodable, direction);
    }

    /// <summary>
    ///     Starts an explosion for something that has died. If the strip routine that would run it has no record free
    ///     there is no explosion, but the thing is still dead.
    /// </summary>
    /// <param name="deadExplodable">The thing that died.</param>
    /// <param name="direction">The way the laser that killed it was going, or null when it was not a laser.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>GETBLK</c> in <c>RRX7.ASM</c>, <c>RRHX4.ASM</c> and <c>RRDX2.ASM</c>. Each
    ///             of the three strip routines has its own records, which its explosions and its appear effects
    ///             share (<see cref="StripEffectTuning.GetPoolSize" />).
    ///         </item>
    ///         <item>Disassembly: <c>$5B6C</c>, <c>$F03A</c> and <c>$46B2</c>.</item>
    ///     </list>
    /// </remarks>
    internal void SpawnExplosion(IExplodable deadExplodable, Direction8? direction)
    {
        var explosion =
            StripEffect.CreateExplosion(deadExplodable, direction, StripClip.CreateFromPortPixels(PlayfieldWall.PlayfieldBounds));
        if (!PlayfieldEntities.Explosions.HasRoomFor(explosion.GetEngine()))
            return; // ROM: no record free → no explosion

        PlayfieldEntities.Explosions.Add(explosion);
    }

    /// <summary>Speeds up every grunt that is still alive, as each grunt's death does (notes §67).</summary>
    internal void SpeedUpGrunts()
    {
        _gruntSpeedProgression.SpeedUp(PlayfieldEntities.Grunts);
    }

    /// <summary>
    ///     A brain has finished reprogramming a family member or, in a two-player simultaneous game, a player (notes §158):
    ///     the prog they turn into appears where they stand.
    /// </summary>
    /// <param name="victim">The family member or player.</param>
    internal void SpawnProgFrom(IBrainVictim victim)
    {
        _midWaveSpawner.SpawnProg(victim);
    }

    /// <summary>
    ///     A Gorf was shot with grunts still to drop: a new one comes on a little later to drop them (port only, notes §152).
    /// </summary>
    /// <param name="gruntsOwed">How many grunts the new Gorf drops.</param>
    /// <param name="dropIntervalSteps">How many steps there are between its drops.</param>
    internal void ScheduleGorfReturn(int gruntsOwed, int dropIntervalSteps)
    {
        _gorfReturns.Add(new GorfReturn(gruntsOwed, dropIntervalSteps, GorfTuning.ReturnDelayTicks));
    }

    /// <summary>The wave's shell count, which only a LASER kill decrements (the fizzle bug, notes §53).</summary>
    internal void CountShellDestroyed()
    {
        _shellsFiredThisWave--;
    }

    /// <summary>Counts one more shell fired this wave.</summary>
    internal void CountShellFired()
    {
        _shellsFiredThisWave++;
    }

    /// <summary>Starts a flash of colour where a laser ran into the wall (notes §63).</summary>
    /// <param name="laserBounds">The laser's box when it hit the wall.</param>
    /// <param name="direction">The way the laser was going.</param>
    internal void SpawnLaserWallFlare(Rectangle laserBounds, Direction8 direction)
    {
        _laserWallFlares.Spawn(laserBounds, direction, PlayfieldWall);
    }

    /// <summary>Leaves a skull where a family member has been killed.</summary>
    /// <param name="position">Where the family member stood.</param>
    internal void LeaveSkull(IntVector2 position)
    {
        PlayfieldEntities.Skulls.Add(new SkullMarker(TextureSet, position));
    }

    /// <summary>
    ///     Says whether an entity is still assembling at a wave start. It does not act and is not drawn; its appear
    ///     effect is.
    /// </summary>
    /// <param name="entity">The entity to test.</param>
    internal bool IsMaterialising(IEntity entity)
    {
        return _waveMaterialisation.IsAssembling(entity);
    }

    /// <summary>
    ///     Makes a robot's beat timer on the tick the game goes live, set so that the robot's first beat comes when the
    ///     arcade's would.
    /// </summary>
    /// <param name="pollArcadeFrames">
    ///     How many fiftieths of a second the robot sleeps between one look at whether the game is
    ///     live and the next.
    /// </param>
    /// <param name="napArcadeFrames">
    ///     How many fiftieths of a second the robot sleeps after the look that finds the game live,
    ///     before its first beat.
    /// </param>
    /// <param name="beatIntervalArcadeFrames">The time from one of the robot's beats to the next.</param>
    /// <returns>The robot's beat timer.</returns>
    internal ArcadeFrameTimer CreateFirstBeatTimer(int pollArcadeFrames, int napArcadeFrames, int beatIntervalArcadeFrames)
    {
        return new ArcadeFrameTimer(ArcadeClock.ToClockUnits(beatIntervalArcadeFrames) -
                                 _waveStartSequence.GetClockUnitsToFirstBeat(pollArcadeFrames, napArcadeFrames));
    }

    /// <summary>
    ///     Asks for a sound that is heard from where its maker is on the playfield: something on the left is heard on the
    ///     left.
    /// </summary>
    /// <param name="soundSequence">The sound's table.</param>
    /// <param name="maker">The box of whatever made the sound.</param>
    internal void PlaySoundFrom(SoundSequence soundSequence, Rectangle maker)
    {
        var pan = StereoPlacement.GetPan(maker, PlayfieldWall.PlayfieldBounds);
        Sound.Play(soundSequence, pan);
    }

    /// <summary>Gets how many fiftieths of a second after the wave is set up the player appears (test hook).</summary>
    /// <returns>The fiftieths of a second.</returns>
    internal int GetPlayerAppearArcadeFrames()
    {
        return _waveStartSequence.PlayerAppearArcadeFrames;
    }

    /// <summary>
    ///     Says whether the player has started to appear, so that the strips of its appear effect are on the screen (test
    ///     hook).
    /// </summary>
    internal bool HasPlayerAppeared()
    {
        return _waveStartSequence.HasPlayerAppeared();
    }

    /// <summary>Changes what has Gorf's lines said. It is what a test uses to hear the lines without a speech voice.</summary>
    /// <param name="gorfLineSayer">What to call with each line.</param>
    internal void SetGorfLineSayer(Action<GorfLine> gorfLineSayer)
    {
        _gorfLineSayer = gorfLineSayer;
    }

    /// <summary>The shortest wait between moves that the grunts' speed-ups may bring a grunt to (test hook).</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRG23.ASM</c> <c>RMXSPD</c>.</item>
    ///         <item>Disassembly: <c>$BE5D</c>.</item>
    ///     </list>
    /// </remarks>
    internal int GetGruntSpeedFloor()
    {
        return _gruntSpeedProgression.Floor;
    }

    /// <summary>How many flashes of colour are showing where lasers hit the wall (test hook).</summary>
    internal int GetLaserWallFlareCount()
    {
        return _laserWallFlares.Flares.Count;
    }

    /// <summary>The flashes of colour that are showing where lasers hit the wall (test hook).</summary>
    internal IReadOnlyList<LaserWallFlare> GetLaserWallFlares()
    {
        return _laserWallFlares.Flares;
    }

    /// <summary>Gets how many fiftieths of a second after the wave is set up the game goes live (test hook).</summary>
    /// <returns>The fiftieths of a second.</returns>
    internal int GetLiveArcadeFrames()
    {
        return _waveStartSequence.LiveArcadeFrames;
    }

    /// <summary>How many robots are still waiting for their turn to appear at the start of the wave (test hook).</summary>
    internal int GetPendingAppearCount()
    {
        return _waveMaterialisation.GetPendingCount();
    }

    /// <summary>
    ///     Makes the game live at once and leaves the player's appear effect out, for a test of something that happens in
    ///     play and not at the start of a wave (test hook).
    /// </summary>
    internal void SkipWaveStart()
    {
        _waveStartSequence.SkipToLive();
        foreach (var playerState in _playerStates)
            playerState.Appear.Skip();
    }

    /// <summary>
    ///     Puts the players on the field: player 1 in the middle of the playfield, or, with a second player, each a little to one
    ///     side of it, player 1 on the left.
    /// </summary>
    /// <param name="playerStart">The middle of the playfield.</param>
    /// <param name="players">The players, with their controls, lives and score, and whether they can be killed.</param>
    private void AddPlayerStates(IntVector2 playerStart, PlayfieldPlayersParams players)
    {
        var firstPlayer = players.FirstPlayer;
        var secondPlayer = players.SecondPlayer;
        var playerInvincibleForTesting = players.InvincibleForTesting;
        var startOffset = secondPlayer is null
            ? IntVector2.Zero
            : new IntVector2(ScreenSize.ToPortPixelsFromArcadePixels(PlayerTuning.SimultaneousStartOffsetArcadePixels), 0);
        AddPlayerState(new Player(EntityParams, playerStart - startOffset, firstPlayer.LivesCounter) { InvincibleForTesting = playerInvincibleForTesting },
            firstPlayer);
        if (secondPlayer is null)
            return;

        AddPlayerState(new Player(EntityParams, playerStart + startOffset, secondPlayer.LivesCounter)
        { InvincibleForTesting = playerInvincibleForTesting, Number = 2 },
            secondPlayer);
    }

    /// <summary>Sets up a player's state on the field: their own lasers, and where they come back to.</summary>
    /// <param name="player">The player.</param>
    /// <param name="playerStateParams">Their controls, lives and score.</param>
    private void AddPlayerState(Player player, PlayerStateParams playerStateParams)
    {
        _players.Add(player);
        _playerStates.Add(new PlayerState(player, playerStateParams, new LaserSlots(EntityParams), player.Position));
    }

    /// <summary>Gets a player's state.</summary>
    /// <param name="player">The player.</param>
    private PlayerState GetPlayerState(Player player)
    {
        return _playerStates.First(playerState => playerState.Player == player);
    }

    /// <summary>
    ///     Port only: in a simultaneous game, brings a player who has finished dying back to their start point after a
    ///     short wait, if they have a life left. The other player plays on meanwhile. A player a brain took comes back at
    ///     once, with no wait, as soon as the prog they were turned into is gone, or the other player is not on the field
    ///     to shoot it (notes §158).
    /// </summary>
    private void BringBackDeadPlayers()
    {
        if (_playerStates.Count == 1 || !IsLive())
            return;

        foreach (var playerState in _playerStates)
        {
            if (!playerState.Player.IsDead() || playerState.Player.Lives <= 0)
                continue;

            if (playerState.WasTakenByBrain)
            {
                if (IsKeptOutByOwnProg(playerState.Player))
                    continue;

                playerState.WasTakenByBrain = false;
                Rejoin(playerState);
                continue;
            }

            // The wait starts on the tick the player finishes dying.
            if (playerState.RejoinTicksRemaining is null)
            {
                playerState.RejoinTicksRemaining = PlayerTuning.RejoinDelayTicks;
                continue;
            }

            playerState.RejoinTicksRemaining--;
            if (playerState.RejoinTicksRemaining > 0)
                continue;

            Rejoin(playerState);
        }
    }

    /// <summary>
    ///     Brings a dead player back on the field at their start point. They are protected for a while, and blink, only if
    ///     the other player is on the field.
    /// </summary>
    /// <param name="playerState">The player's state.</param>
    private void Rejoin(PlayerState playerState)
    {
        var player = playerState.Player;
        player.Rejoin(playerState.StartPosition);
        if (_players.GetAlivePlayersExcept(player).Count > 0)
            player.ProtectAfterDeath();

        playerState.RescuesThisLife = 0;
        playerState.RejoinTicksRemaining = null;
    }

    /// <summary>
    ///     Says whether a player a brain took must stay off the field: the prog they were turned into is still loose, and
    ///     the other player is on the field to shoot it (notes §158).
    /// </summary>
    /// <param name="player">The player.</param>
    private bool IsKeptOutByOwnProg(Player player)
    {
        var isOwnProgLoose = PlayfieldEntities.Progs.FindFirstAlive(prog => prog.FormerPlayer == player) is not null;
        var isOtherPlayerOnPlayfield = _players.FindFirstAlive(other => other != player) is not null;
        return isOwnProgLoose && isOtherPlayerOnPlayfield;
    }

    /// <summary>Announces that the wave has started, on the field's first tick and never again.</summary>
    private void RaiseWaveStartedOnce()
    {
        if (_hasRaisedWaveStarted)
            return;

        _hasRaisedWaveStarted = true;
        GameEvents.Raise(new GameEvent(GameEventKind.WaveStarted, IntVector2.Zero));
    }

    /// <summary>
    ///     Tells every robot that was on the field at the start of the wave that the game has gone live, so that each
    ///     sets the time of its first move.
    /// </summary>
    private void TellRobotsTheGameIsLive()
    {
        foreach (var robot in GetRobotsInAppearOrder().OfType<IWaveStartRobot>())
            robot.BeginPlay(this);
    }

    /// <summary>
    ///     Lists the robots that the arcade keeps on its robot list, in the order its appear loop meets them. The arcade
    ///     puts each new robot at the head of the list, so the loop meets the kind that was set up last first, and within a
    ///     kind the robot that was made last first.
    /// </summary>
    /// <returns>The robots, from the first the loop meets to the last.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRS22.ASM</c> <c>GETRBV</c> (<c>LDD RPTR / STX RPTR</c>), and
    ///             <c>RRG23.ASM</c> <c>APPEAR</c>, which walks <c>RPTR</c>.
    ///         </item>
    ///         <item>Disassembly: the list at <c>$9821</c>.</item>
    ///     </list>
    /// </remarks>
    private IEnumerable<IEntity> GetRobotsInAppearOrder()
    {
        return EnemyKinds.KindsOnRobotListInAppearOrder.SelectMany(kind => PlayfieldEntities.GetEntitiesLastFirst(kind.Kind));
    }

    /// <summary>
    ///     Opens doors in the walls the schedule picks, when it says the robots held back are due to come in (notes §157).
    ///     Each door, once open, lets a batch of them through.
    /// </summary>
    private void ReleaseHeldBackRobotsWhenDue()
    {
        if (!_doorwayReleaseSchedule.IsReleaseDue(PlayfieldEntities.CountAliveEnemiesWhoMustDie(), _doorwaySpawnStrategy.CountRobotsWaiting(), _wallDoors.Doors.Count))
            return;

        var sides = _doorwayReleaseSchedule.GetSidesToOpen(_players);
        if (sides.Count == 0)
            return;

        foreach (var side in sides)
            _wallDoors.Open(side);

        _doorwayReleaseSchedule.RecordRelease();
    }

    /// <summary>Plays one step for all the grunts together, if any of them moved.</summary>
    /// <remarks>Original source: <c>RRP8.ASM</c> <c>ROBX</c> for the grunts' step (<c>RMVSND</c>).</remarks>
    private void PlayGruntMovementSound()
    {
        if (PlayfieldEntities.Grunts.HasAnyStepped())
            Sound.Play(SoundTables.RobotMove);
    }

    /// <summary>Counts down to each Gorf that is to come back, and puts it on the field when its time is up.</summary>
    private void LetGorfsReturn()
    {
        foreach (var gorfReturn in _gorfReturns)
            gorfReturn.Tick();

        var due = _gorfReturns.Where(gorfReturn => gorfReturn.IsDue()).ToList();
        _gorfReturns.RemoveAll(gorfReturn => gorfReturn.IsDue());
        foreach (var gorfReturn in due)
            _midWaveSpawner.SpawnReturningGorf(gorfReturn.GruntsOwed, gorfReturn.DropIntervalSteps);
    }

    /// <summary>Plays a bounce for each tank shell that bounced.</summary>
    /// <remarks>Original source: <c>RRTK4.ASM</c> for the shell's bounce (<c>SRBSND</c>). Disassembly: <c>$4FCD</c>.</remarks>
    private void PlayShellReboundSounds()
    {
        foreach (var shell in PlayfieldEntities.TankShells.GetBouncedThisUpdate())
            PlaySoundFrom(SoundTables.ShellRebound, shell.GetBounds());
    }

    /// <summary>
    ///     Responds to every collision in the arcade's order, then freezes the game for a moment if the player has just
    ///     been killed. Nothing collides until the game is live.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>PLS2</c>, which makes the collision process (
    ///             <c>
    ///                 MAKP
    ///                 COLCHK
    ///             </c>
    ///             ) only as the game goes live.
    ///         </item>
    ///         <item>Disassembly: <c>$2895</c>.</item>
    ///     </list>
    ///     Each result is responded to before the next is looked for, so each check sees the field as it is after each
    ///     response: a laser that has hit something is gone before the next robot is tried.
    /// </remarks>
    private void ResolveCollisions()
    {
        if (!IsLive())
            return;

        var playersAliveBefore = GetAlivePlayers();

        foreach (var collisionResult in GetCollisionResultsInArcadeOrder())
            _collisionResponder.Respond(collisionResult);

        // A player a brain has taken makes no death sound: the brain's own sounds play (notes §158).
        foreach (var player in playersAliveBefore.GetDyingPlayers().Where(player => !player.IsBeingReprogrammed))
        {
            // Port only: with two players on the field the other one plays on, so the game does not freeze.
            if (_playerStates.Count == 1)
                _hitStopTicksRemaining = PlayerTuning.HitStopTicks;
            // R5 $30EF (KILL_PLAYER): the death sound ($26D9, p238).
            PlaySoundFrom(SoundTables.PlayerDeath, player.GetBounds());
        }
    }

    /// <summary>
    ///     Finds every collision on the field, each entity working out what it touches, in the order the arcade checks
    ///     them. The order is behaviour: a laser is spent on the first thing it meets, and a player's death is checked
    ///     before a rescue.
    /// </summary>
    /// <returns>
    ///     The results, found one at a time. Nothing is looked for until the result before it has been responded to.
    /// </returns>
    /// <remarks>
    ///     Lasers against the wall are not here: a laser tests the wall itself as it moves. No check makes a spheroid, an
    ///     enforcer, a quark or a tank fatal to touch; they harm the player only through what they drop and fire.
    /// </remarks>
    private IEnumerable<CollisionResult> GetCollisionResultsInArcadeOrder()
    {
        var electrodes = PlayfieldEntities.Electrodes;
        IEnumerable<CollisionResult>[] resultsInArcadeOrder =
        [
            GetLaserHits(),
            GetHeldPlayerHits(),
            PlayfieldEntities.Grunts.GetElectrodeHits(electrodes),
            PlayfieldEntities.BerzerkRobots.GetElectrodeHits(electrodes),
            PlayfieldEntities.Hulks.GetElectrodeHits(electrodes),
            _players.GetElectrodeHits(electrodes),
            _players.GetEnemiesTouchingInvinciblePlayers(PlayfieldEntities),
            _players.GetDeadlyTouches(PlayfieldEntities),
            PlayfieldEntities.Brains.GetVictimsLost(),
            PlayfieldEntities.Brains.GetCatches(this),
            PlayfieldEntities.Hulks.GetFamilyMembersStomped(PlayfieldEntities.FamilyList, this),
            PlayfieldEntities.FamilyList.GetRescues(_players)
        ];

        return resultsInArcadeOrder.SelectMany(results => results);
    }

    /// <summary>Finds what the players' lasers hit, kind by kind in <see cref="EnemyKinds.All" />'s order.</summary>
    /// <returns>The hits, found one at a time. A laser cannot hit two things in one tick.</returns>
    /// <remarks>What a hit does to a robot, the sound it makes and its score all come from the kind's own row.</remarks>
    private IEnumerable<LaserHitResult> GetLaserHits()
    {
        foreach (var enemyKindRow in EnemyKinds.All)
            foreach (var playerState in _playerStates)
                foreach (var hit in playerState.LaserSlots.GetHits(enemyKindRow, PlayfieldEntities))
                    yield return hit;
    }

    /// <summary>
    ///     Finds each player's laser that hits the other player while a brain holds them (port only, notes §158). A laser
    ///     never hits its own player.
    /// </summary>
    /// <returns>The hits, found one at a time.</returns>
    private IEnumerable<LaserHitHeldPlayerResult> GetHeldPlayerHits()
    {
        foreach (var playerState in _playerStates)
        {
            PlayerList others = _players.GetPlayersExcept(playerState.Player);
            foreach (var hit in playerState.LaserSlots.GetHeldPlayerHits(others))
                yield return hit;
        }
    }

    /// <summary>A door in the wall has opened: the doorway spawn strategy decides what comes through it (notes §157).</summary>
    /// <param name="door">The door.</param>
    void IWallDoorEvents.RaiseDoorOpened(WallDoor door)
    {
        _doorwaySpawnStrategy.Admit(door);
    }

    /// <summary>Everything that was coming through a door has come through: the wall is told to shut it (notes §157).</summary>
    /// <param name="door">The door.</param>
    void IDoorwayEvents.RaiseDoorwayFinished(WallDoor door)
    {
        _wallDoors.Close(door.Side);
    }

    /// <summary>
    ///     Moves one entity on by a tick, unless it is dead or still appearing. The arcade keeps the robots still until the
    ///     whole appear sequence is done (notes §62).
    /// </summary>
    /// <param name="entity">The entity to move on.</param>
    /// <param name="gameTime">The time for this tick.</param>
    void IEntityUpdateAndDraw.UpdateEntity(IEntity entity, GameTime gameTime)
    {
        if (!entity.IsDead() && !IsMaterialising(entity))
            entity.Update(gameTime, this);
    }

    /// <summary>Draws an entity unless it is still materialising.</summary>
    /// <param name="entity">The entity to draw.</param>
    /// <param name="spriteBatch">The batch to draw into.</param>
    void IEntityUpdateAndDraw.DrawEntity(IEntity entity, SpriteBatch spriteBatch)
    {
        if (!IsMaterialising(entity))
            entity.Draw(spriteBatch);
    }
}
