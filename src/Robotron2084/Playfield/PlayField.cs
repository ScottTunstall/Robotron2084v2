using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.Gorfs;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Missiles.TankShells;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Palette;
using Robotron2084.Playfield.Models;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Spawning.Models;
using Robotron2084.Playfield.Walls;
using Robotron2084.Playfield.WaveStart;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield;

/// <summary>
///     The playfield is where one wave of the game is played. It holds the player, the robots and the family, and it is in
///     charge of them.
///     The game runs in ticks. A tick is one step of the game's clock, and there are 60 of them every second. MonoGame,
///     the toolkit the game is built with, keeps the clock and runs <see cref="RobotronGame" /> once for each tick.
///     On each tick the playfield calls <see cref="IEntity.Update" /> on every character on it, and then checks
///     what has touched what.
///     It does not invoke the Update method during the short freeze after the player dies, or one that is still appearing
///     at the start of a wave.
///     A beat is a character's own turn to think and move. The playfield does not decide when a beat happens. It only
///     calls <c>Update</c>, and each character works out for itself whether this tick is one of its beats.
///     So a tick belongs to the playfield, and a beat belongs to a character. Ticks come at a steady rate. Beats come less
///     often, so each kind of character has its own pace.
/// </summary>
/// <remarks>
///     The playfield coordinates; the rules live elsewhere. The players are in <see cref="PlayfieldPlayers" />, and
///     everything else on the playfield is in <see cref="PlayfieldEntities" />. How each kind is put there at the start of a
///     wave is its <see cref="IWaveStartSpawnStrategy" />, and during the wave it is one of the <see cref="MidWaveSpawners" />. What touches
///     what is worked out by the entities themselves, which only report it; <see cref="PlayfieldCollisions" /> calls their
///     checks in the arcade's order, and <see cref="CollisionResponder" /> responds to each report. Whether two things are
///     touching is the <see cref="IContactTestStrategy" /> the playfield is given, which every entity is built with.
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
///         The playfield then calls each entity's <see cref="IEntity.Update" />,
///         through <see cref="PlayfieldEntities.UpdateAll" /> and <see cref="IEntityUpdateAndDraw.UpdateEntity" />. What an entity does with a tick
///         is the entity's own business, and is described on the entity (CMT-16).
///     </para>
/// </remarks>
public sealed class PlayField : IRobotFreeze, IEntityUpdateAndDraw, IGameEvents
{
    /// <summary>Where the playfield passes on what happens on it, for the rest of the game.</summary>
    private readonly IGameEvents _outerGameEvents;

    /// <summary>Finds and deals with everything that touches.</summary>
    private readonly PlayfieldCollisions _playfieldCollisions;

    private readonly ArcadeSlowdown _arcadeSlowdown;

    /// <summary>The doors in the walls, and the robots that come through them (notes §157).</summary>
    private readonly WallDoorways _wallDoorways;

    /// <summary>Ticks left of the freeze that follows the player's death.</summary>
    private int _hitStopTicksRemaining;

    /// <summary>Makes the playfield for one wave and puts everything on it.</summary>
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

        var waveParams = waveStart.WaveParams;
        var random = entityParams.Random;
        var innerBounds = display.InnerBounds;
        var middleColumn = ScreenSize.ToWholeColumns(innerBounds.Width / 2);
        var middleRow = ScreenSize.ToWholeRows(innerBounds.Height / 2);

        // On a whole column and row, or the player could never stand exactly against a wall.
        var playerStart = new IntVector2(
            innerBounds.X + ScreenSize.ToPortPixelsFromColumns(middleColumn + PlayerTuning.StartColumnsFromMiddle),
            innerBounds.Y + ScreenSize.ToPortPixelsFromArcadePixels(middleRow + PlayerTuning.StartRowsFromMiddle));

        // The entities announce what happens to them to the playfield, which passes it on.
        _outerGameEvents = entityParams.GameEvents;
        EntityParams = new EntityParams(entityParams.TextureSet, this, random, entityParams.ContactTestStrategy);
        WaveParams = waveParams;
        GamePalette = display.GamePalette;
        PlayfieldWall = new PlayfieldWall(innerBounds, display.WallColourCycle);

        PlayfieldEntities = new PlayfieldEntities(this);
        _arcadeSlowdown = new ArcadeSlowdown(PlayfieldEntities);
        PlayfieldPlayers = new PlayfieldPlayers(this, playerStart, players);
        PlayfieldEffects = new PlayfieldEffects(this);
        TankShellLimit = new TankShellLimit(PlayfieldEntities.TankShells, waveStart.ArcadeBugs.TankShellBugEnabled);
        MidWaveSpawners = new MidWaveSpawners(this, PlayfieldEntities);
        GorfReturns = new GorfReturns(this, PlayfieldEntities.Gorfs);
        _playfieldCollisions = new PlayfieldCollisions(this);
        _wallDoorways = new WallDoorways(this, random);
        GruntSpeedProgression = new GruntSpeedProgression(waveParams.ShortestGruntMoveDelay);

        // Each kind's spawn strategy is in its registry row, so a new kind needs no edit here (notes §119). The family goes on after
        // the hulks, the brains and the tanks, and the electrodes and the grunts keep clear of all of them (ROM $2831 to $2858).
        var spawnPlacement = new SpawnPlacement(random, innerBounds, [.. Players.Select(player => player.Position)]);
        var waveStartSpawnParams = new WaveStartSpawnParams(this, PlayfieldEntities, spawnPlacement, random, waveStart.FamilySlotsLeftOver ?? []);
        foreach (var enemyKindRow in EnemyKinds.KindsPutDownBeforeFamily)
            enemyKindRow.Spawn!.Spawn(waveStartSpawnParams);

        new WaveStartFamilySpawnStrategy().Spawn(waveStartSpawnParams);
        foreach (var enemyKindRow in EnemyKinds.KindsPutDownAfterFamily)
            enemyKindRow.Spawn!.Spawn(waveStartSpawnParams);

        FamilyCountAtStart = PlayfieldEntities.FamilyList.CountAlive();
        RobotsThatCanBeKilledAtStart = CountRobotsThatCanBeKilledLeft();

        WaveStartPhase = new WaveStartPhase(this, random);
        if (waveParams.TimeLimitInSeconds > 0)
            TimeLimit = new WaveTimeLimit(this);
        if (waveParams.SayBonusWave)
            BonusWaveMessage = new BonusWaveMessage(this);

        // With the bug switched off, each brain picks again now that there is a family to pick from.
        if (!waveStart.ArcadeBugs.BrainsChaseMikeyBugEnabled)
            PlayfieldEntities.Brains.RetargetAll(PlayfieldEntities.FamilyList);
    }

    /// <summary>How many family members the playfield started with.</summary>
    public int FamilyCountAtStart { get; }

    /// <summary>How many robots that can be killed the playfield started with, counting those held back for the doors.</summary>
    public int RobotsThatCanBeKilledAtStart { get; }

    /// <summary>Player 1, who is on every playfield. In a two-player simultaneous game, <see cref="Players" /> holds both.</summary>
    public Player Player => Players[0];

    /// <summary>Every player on the playfield, player 1 first: one, or two in a two-player simultaneous game.</summary>
    public PlayerList Players => PlayfieldPlayers.Players;

    /// <summary>The wall round the playfield.</summary>
    public PlayfieldWall PlayfieldWall { get; }

    /// <summary>The wave's numbers: how many of each kind, and how fast.</summary>
    public WaveParams WaveParams { get; }

    /// <summary>The wave's time limit, or null when it has none.</summary>
    internal WaveTimeLimit? TimeLimit { get; }

    /// <summary>The message at the start of a bonus wave, or null on any other wave.</summary>
    internal BonusWaveMessage? BonusWaveMessage { get; }

    /// <summary>What every entity on this playfield shares with the rest of the game: sprites, where it announces events, and random numbers.</summary>
    internal EntityParams EntityParams { get; }

    /// <summary>Where the player and the playfield's entities announce what happens to them: the playfield itself, which passes it on.</summary>
    internal IGameEvents GameEvents => EntityParams.GameEvents;

    /// <summary>The live palette, or null in a test. The player's death fade writes to it (notes §66).</summary>
    internal GamePalette? GamePalette { get; }

    /// <summary>The texture set this playfield's entities are built and drawn with.</summary>
    internal TextureSet TextureSet => EntityParams.TextureSet;

    /// <summary>The Gorfs that are to come back on.</summary>
    internal GorfReturns GorfReturns { get; }

    /// <summary>What says the Gorfs' lines.</summary>
    internal GorfLineSayer GorfLineSayer { get; } = new();

    /// <summary>True when the robots, their shots and the family miss this tick, as <see cref="ArcadeSlowdown" /> decides.</summary>
    internal bool IsRobotsTickMissed => _arcadeSlowdown.IsRobotsTickMissed;

    /// <summary>Speeds the grunts up as the wave goes on.</summary>
    internal GruntSpeedProgression GruntSpeedProgression { get; }

    /// <summary>The flashes the players' lasers leave where they hit the wall.</summary>
    internal LaserWallFlares LaserWallFlares { get; } = new();

    /// <summary>Put robots and shots on the playfield after the wave has started, and say whether there is room for them.</summary>
    internal MidWaveSpawners MidWaveSpawners { get; }

    /// <summary>The explosions, bursts, skulls and bonuses that deaths and rescues leave.</summary>
    internal PlayfieldEffects PlayfieldEffects { get; }

    /// <summary>Everything on the playfield apart from the players, kind by kind.</summary>
    internal PlayfieldEntities PlayfieldEntities { get; }

    /// <summary>The players, with the lasers, score and controls of each.</summary>
    internal PlayfieldPlayers PlayfieldPlayers { get; }

    /// <summary>How many more shells the tanks may fire this wave.</summary>
    internal TankShellLimit TankShellLimit { get; }

    /// <summary>The start of the wave: the robots and the players appearing, then the moment the game goes live.</summary>
    internal WaveStartPhase WaveStartPhase { get; }

    /// <summary>Moves the whole playfield on by one tick.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    public void Update(GameTime gameTime)
    {
        if (IsFrozenByHitStop())
            return;

        // Asked before the start of the wave moves on, so the robots never miss the tick the game goes live on.
        if (IsLive())
            _arcadeSlowdown.Update();

        WaveStartPhase.Update();
        BonusWaveMessage?.Update();

        UpdateGruntSpeed();
        WaveStartPhase.BringEveryoneOn();
        LaserWallFlares.Update();
        PlayfieldWall.Update(gameTime);

        if (!RobotsFrozen())
        {
            GorfReturns.Update();
            _wallDoorways.Update();
        }

        PlayfieldPlayers.Update(gameTime);
        if (IsLive())
        {
            PlayfieldPlayers.BringBackDeadPlayers();
            TimeLimit?.Update();
        }

        UpdateEntities(gameTime);

        // Nothing collides until the game is live (ROM: RRG23.ASM PLS2 makes the collision process, COLCHK, as the game goes live; $2895).
        if (IsLive())
            ResolveCollisions();

        // Prune: remove Dead entries from every list (pruning = count decrement, spec).
        PlayfieldEntities.PruneDead();
    }

    /// <summary>Draws the playfield: the wall, then everything on it from the back to the front, with the player last but for the bonus wave message.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        // The countdown is behind everything.
        TimeLimit?.Draw(spriteBatch);

        // The flares go OVER the wall (RRG23 LASDIE), exactly as the ROM writes those pixels.
        DrawWall(spriteBatch);
        LaserWallFlares.Draw(spriteBatch, TextureSet, WaveParams.WaveNumber);

        // The electrodes, the family and their markers, then the robots.
        PlayfieldEntities.DrawBehindShots(spriteBatch);
        WaveStartPhase.DrawTransport(spriteBatch, TextureSet);

        // The enemy shots, then the explosions and the bursts, go over the players' lasers and under the players.
        PlayfieldPlayers.DrawLasers(spriteBatch);
        PlayfieldEntities.DrawInFrontOfShots(spriteBatch);

        // Of everything on the playfield, the player is ALWAYS last (spec states this explicitly twice).
        if (IsPlayerVisible())
            PlayfieldPlayers.Draw(spriteBatch);

        // The message is in front of everything.
        BonusWaveMessage?.Draw(spriteBatch);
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
        PlayfieldWall.Draw(spriteBatch, TextureSet.WallPixelTexture,
            GamePalette?.GetColour(WavePaletteTables.GetWallPaletteIndex(WaveParams.WaveNumber)), _wallDoorways.Doors);
    }

    /// <summary>Takes the wall away, and the electrodes with it. The wall is not drawn after this.</summary>
    public void RemoveWall()
    {
        PlayfieldWall.Remove();
        LaserWallFlares.Clear();
        PlayfieldEntities.Electrodes.Clear();
        PlayfieldEntities.IndestructibleElectrodes.Clear();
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
        return !IsLive() || PlayfieldPlayers.IsOnlyPlayerDying();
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
        return WaveStartPhase.IsLive();
    }

    /// <summary>
    ///     Says whether the wave is won: every enemy who must die is gone (<see cref="PlayfieldEntities.AreEnemiesWhoMustDieGone" />). A wave
    ///     with doors in its walls is not won until every robot it held back has come in and every door has shut (notes §157).
    ///     A wave with a time limit (port only, notes §177) also ends when its time is up, and goes on until then while there
    ///     is anyone left to rescue.
    /// </summary>
    public bool IsWaveCleared()
    {
        if (TimeLimit is not null && TimeLimit.IsTimeUp())
            return true;

        var isRescueStillOn = TimeLimit is not null && PlayfieldEntities.FamilyList.AnyAlive();
        return !isRescueStillOn && PlayfieldEntities.AreEnemiesWhoMustDieGone() && !GorfReturns.IsAnyWaiting() && _wallDoorways.AreAllDone();
    }

    /// <summary>Gets the wave the next life starts with: this wave, with only what is still on the playfield.</summary>
    /// <returns>The wave's parameters with the counts of what is left.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRG23.ASM</c> <c>PLEND</c> (from <c>PLEND1</c>), <c>PLSAV</c> and <c>PLRES</c>
    ///         </item>
    ///         <item>Disassembly: the player-death routine and the player save and restore routines it calls</item>
    ///     </list>
    ///     <para>
    ///         A robot or a family member that was killed, or rescued, stays gone. The robots still waiting to come through
    ///         the doors, even those a door had taken, are held back again (notes §157). A time limit goes on from where it
    ///         was. A bonus wave is not announced again.
    ///     </para>
    /// </remarks>
    public WaveParams GetWaveParamsForNextLife()
    {
        var waveOfSurvivors = PlayfieldEntities.GetWaveParamsForSurvivors(WaveParams) with { TimeLimitInSeconds = TimeLimit?.SecondsLeft ?? 0, SayBonusWave = false };
        return _wallDoorways.GetWaveParamsWithRobotsHeldBack(waveOfSurvivors);
    }

    /// <summary>
    ///     Counts the robots that can be killed and are still to be killed: those alive on the playfield
    ///     (<see cref="PlayfieldEntities.CountAliveRobotsThatCanBeKilled" />), and those waiting to come through the doors.
    /// </summary>
    public int CountRobotsThatCanBeKilledLeft()
    {
        return PlayfieldEntities.CountAliveRobotsThatCanBeKilled() + _wallDoorways.CountRobotsWaiting();
    }

    /// <summary>Gets how many family members the players have rescued on this playfield, both players together.</summary>
    public int GetRescuedFamilyCount()
    {
        return PlayfieldPlayers.GetRescuedFamilyCount();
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

    /// <summary>Speeds up every grunt that is still alive, as each grunt's death does (notes §67).</summary>
    internal void SpeedUpGrunts()
    {
        GruntSpeedProgression.SpeedUp(PlayfieldEntities.Grunts);
    }

    /// <summary>Starts a flash of colour where a laser ran into the wall (notes §63).</summary>
    /// <param name="laserBounds">The laser's box before the move that took it into the wall.</param>
    /// <param name="direction">The way the laser was going.</param>
    internal void SpawnLaserWallFlare(Rectangle laserBounds, Direction8 direction)
    {
        LaserWallFlares.Spawn(laserBounds, direction, PlayfieldWall);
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
    ///     Makes the game live at once and leaves the player's appear effect out, for a test of something that happens in
    ///     play and not at the start of a wave (test hook).
    /// </summary>
    internal void SkipWaveStart()
    {
        WaveStartPhase.SkipToLive();
        PlayfieldPlayers.SkipAppear();
    }

    /// <summary>
    ///     Counts down the hit-stop, the short freeze when a player dies, and says whether the playfield is frozen by it. The
    ///     frozen playfield is still drawn.
    /// </summary>
    /// <returns>True when nothing moves on this tick.</returns>
    private bool IsFrozenByHitStop()
    {
        if (_hitStopTicksRemaining == 0)
            return false;

        _hitStopTicksRemaining--;
        return true;
    }

    /// <summary>Speeds the grunts up when it is time to.</summary>
    /// <remarks>The arcade times its checks from when the game goes live (ROM: <c>RRG23.ASM</c> <c>PLS2</c>, <c>CLR STATUS</c>).</remarks>
    private void UpdateGruntSpeed()
    {
        if (IsLive() && !IsRobotsTickMissed)
            GruntSpeedProgression.Update(PlayfieldEntities.Grunts, WaveStartPhase.GetLiveClockUnitsThisTick());
    }

    /// <summary>Moves on everything but the players, or only what is not slowed down when the robots miss this tick.</summary>
    /// <param name="gameTime">The time for this tick.</param>
    private void UpdateEntities(GameTime gameTime)
    {
        if (IsRobotsTickMissed)
        {
            PlayfieldEntities.UpdateAllThatAreNeverSlowed(gameTime);
            return;
        }

        PlayfieldEntities.UpdateAll(gameTime);
        PlayShellReboundSounds();
        PlayGruntMovementSound();
    }

    /// <summary>Plays one step for all the grunts together, if any of them moved.</summary>
    /// <remarks>Original source: <c>RRP8.ASM</c> <c>ROBX</c> for the grunts' step (<c>RMVSND</c>).</remarks>
    private void PlayGruntMovementSound()
    {
        if (PlayfieldEntities.Grunts.HasAnyStepped())
            Sound.Play(SoundTables.RobotMove);
    }

    /// <summary>Plays a bounce for each tank shell that bounced.</summary>
    /// <remarks>Original source: <c>RRTK4.ASM</c> for the shell's bounce (<c>SRBSND</c>). Disassembly: <c>$4FCD</c>.</remarks>
    private void PlayShellReboundSounds()
    {
        foreach (var shell in PlayfieldEntities.TankShells.GetBouncedThisUpdate())
            PlaySoundFrom(SoundTables.ShellRebound, shell.GetBounds());
    }

    /// <summary>
    ///     Deals with everything that touches, then plays the sound of each player's death and freezes the game for a moment.
    /// </summary>
    private void ResolveCollisions()
    {
        foreach (var player in _playfieldCollisions.Resolve())
        {
            // Port only: with two players on the playfield the other one plays on, so the game does not freeze.
            if (Players.Count == 1)
                _hitStopTicksRemaining = PlayerTuning.HitStopTicks;
            // R5 $30EF (KILL_PLAYER): the death sound ($26D9, p238).
            PlaySoundFrom(SoundTables.PlayerDeath, player.GetBounds());
        }
    }

    /// <summary>Passes on something that has happened on the playfield to the rest of the game, and then to the doorways.</summary>
    /// <param name="gameEvent">What happened and where.</param>
    void IGameEvents.Raise(GameEvent gameEvent)
    {
        _outerGameEvents.Raise(gameEvent);
        _wallDoorways.Handle(gameEvent);
    }

    /// <summary>
    ///     Moves one entity on by a tick, unless it is dead or still appearing. The arcade keeps the robots still until the
    ///     whole appear sequence is done (notes §62).
    /// </summary>
    /// <param name="entity">The entity to move on.</param>
    /// <param name="gameTime">The time for this tick.</param>
    void IEntityUpdateAndDraw.UpdateEntity(IEntity entity, GameTime gameTime)
    {
        if (!entity.IsDead() && !WaveStartPhase.IsMaterialising(entity))
            entity.Update(gameTime, this);
    }

    /// <summary>Draws an entity unless it is still materialising.</summary>
    /// <param name="entity">The entity to draw.</param>
    /// <param name="spriteBatch">The batch to draw into.</param>
    void IEntityUpdateAndDraw.DrawEntity(IEntity entity, SpriteBatch spriteBatch)
    {
        if (!WaveStartPhase.IsMaterialising(entity))
            entity.Draw(spriteBatch);
    }
}
