using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Missiles.Sparks;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Enemies.Enforcers;

/// <summary>
///     An enforcer is a small, fast robot dropped by spheroids. It grows in place for a moment, then flies around
///     firing sparks at you.
/// </summary>
/// <seealso cref="Spheroid" />
/// <seealso cref="Spark" />
/// <remarks>
///     It acts on a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. <see cref="_beatArcadeFrameTimer" /> says when it is time for the next <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
///     It also moves steadily, timed by <see cref="_moveArcadeFrameTimer" />, and <see cref="_growArcadeFrameTimer" /> times its growing.
///     Its shots have a slower <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> of their own, counted by <see cref="_ticksToFireBeat" />.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRC11.ASM</c>, routine <c>ENFR1</c> (with <c>ENFNV</c>, <c>ENFDRP</c>
///             sub-blocks)
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_AI</c> (<c>$139D</c>). The enforcer is made in
///             <c>DROP_ENFORCER</c>/<c>CREATE_ENFORCER</c>
///         </item>
///     </list>
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.Enforcer" />) to the <see cref="IGameEvents" /> it is given.
///     </para>
/// </remarks>
public sealed class Enforcer : IEntity, IExplodable, IRemovable, IRunsOff
{
    /// <summary>
    ///     How fast the enforcer goes for each pixel of the gap to the spot it is heading for, in 256ths of a pixel a move. So
    ///     it covers a 128th of the gap on each move.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>ENFNV</c>.</item>
    ///         <item>
    ///             Disassembly: <c>PICK_ENFORCER_DESTINATION</c> (<c>$13B5</c>), <c>ASLB / ROLA</c> at <c>$13DA</c> and
    ///             <c>$13FE</c>, which doubles the gap.
    ///         </item>
    ///     </list>
    /// </remarks>
    private const int ApproachSubpixelsPerPixel = 2;

    /// <summary>
    ///     The arcade keeps a column in one byte. A spot this many columns or more to the left of the left wall is below 0
    ///     there, so it comes out as one far to the right.
    /// </summary>
    /// <remarks>Disassembly: <c>$13C0</c>, <c>ADDB $5E</c>, with the left wall at column <c>$07</c>.</remarks>
    private const int ColumnsLeftOfWallBeforeWrap = 8;

    /// <summary>How many different columns the arcade's one byte can hold.</summary>
    private const int ColumnByteValues = 256;

    /// <summary>
    ///     The enforcer heads for a random spot near the player. This is how many columns wide the area is that the spot is
    ///     picked from, with the player in the middle of it.
    /// </summary>
    /// <remarks>Disassembly: <c>$13BD</c> to <c>$13BF</c>, which makes a random number from -16 to 15.</remarks>
    private const int DestinationZoneColumns = 32;

    /// <summary>How many rows tall the area the enforcer heads for is (see <see cref="DestinationZoneColumns" />).</summary>
    /// <remarks>Disassembly: <c>$13E1</c> to <c>$13E3</c>.</remarks>
    private const int DestinationZoneRows = 32;

    /// <summary>
    ///     A spot up to this many rows above the top wall is moved down to the top row. A spot higher than that is moved to the
    ///     bottom row.
    /// </summary>
    /// <remarks>Disassembly: <c>$13F0</c>, <c>CMPB #$0C</c>, with the top wall at row <c>$18</c>.</remarks>
    private const int RowsAboveTopWallKeptAtTop = 0x18 - 0x0C;

    /// <summary>
    ///     How many different waits there are before the enforcer picks a new spot to head for: from 0 up to one less than this
    ///     many <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see>, where 0 means <see cref="BeatsWhenCountdownIsZero" />.
    /// </summary>
    /// <remarks>Disassembly: <c>$13B8</c>, <c>ANDA #$1F</c>.</remarks>
    private const int NewDestinationBeatsMaxExclusive = 32;

    /// <summary>
    ///     How many <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> a countdown that starts at 0 takes. The arcade
    ///     takes 1 off before it looks, so 0 becomes 255 and counts all the way down.
    /// </summary>
    /// <remarks>Disassembly: <c>$139F</c>, <c>DEC $000E,U / BNE</c>.</remarks>
    private const int BeatsWhenCountdownIsZero = 256;

    /// <summary>
    ///     How big the enforcer is, in port pixels. It is the size of the enforcer's sprite.
    /// </summary>
    private static readonly (int Width, int Height) CollisionSize =
        (ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.EnforcerCollisionSize.Height));

    private readonly int _fireIntervalBeats;
    private readonly IGameEvents _gameEvents;
    private readonly ArcadeFrameTimer _growArcadeFrameTimer = new();

    /// <summary>Times the enforcer's moves.</summary>
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = ArcadeFrameTimer.CreateDue(ArcadeClock.MoveIntervalArcadeFrames);

    private readonly Random _random;
    private readonly TextureSet _textureSet;
    private ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private int _fireBeatsRemaining;

    /// <summary>Which of the growing animation frames is showing, counting from 0.</summary>
    private int _growStep;

    private int _newDestinationBeatsRemaining;

    /// <summary>How many ticks are left until the next of the beats that the wait between sparks is counted in.</summary>
    private int _ticksToFireBeat = EnforcerTuning.FireBeatIntervalTicks;
    private IntVector2 _position;

    /// <summary>How the enforcer runs off the screen, once it has been told to (<see cref="RunOff" />); null until then.</summary>
    private RunOffMotion? _runOff;
    private IntVector2 _remainderSubpixels;

    /// <summary>
    ///     How far the enforcer goes on each move, sideways and up or down, in 256ths of a pixel. It moves steadily,
    ///     separately from its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>.
    /// </summary>
    private IntVector2 _velocitySubpixels;

    /// <summary>Makes an enforcer. It cannot move until it has grown.</summary>
    /// <param name="entityParams">
    ///     What the enforcer shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick where it heads for and how long it waits between shots.
    /// </param>
    /// <param name="position">Where the enforcer's top-left corner is.</param>
    /// <param name="fireIntervalBeats">
    ///     The most fire beats (<see cref="EnforcerTuning.FireBeatIntervalTicks" />) this wave's enforcer waits between
    ///     shots. Each wait is a random number of them from 1 up to this.
    /// </param>
    /// <remarks>ROM: <c>ENSTIM</c>.</remarks>
    public Enforcer(
        EntityParams entityParams,
        IntVector2 position,
        int fireIntervalBeats)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _position = position;
        _random = entityParams.Random;
        _fireIntervalBeats = fireIntervalBeats;
        // The first shot comes after a random number of fire beats.
        _fireBeatsRemaining = ArcadeRandom.PickUpTo(entityParams.Random, _fireIntervalBeats);
    }

    /// <summary>Alive until it is killed. It is never Dying, because it has no death animation.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the enforcer's top-left corner is.</summary>
    /// <remarks>The ROM's OBJX/OBJY.</remarks>
    public IntVector2 Position => _position;

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>. The enforcer grows, then it moves. On a <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> it picks where to head for, and on a fire beat it fires a spark,
    ///     if it is time to.
    /// </summary>
    /// <param name="gameTime">Not used. The enforcer counts <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">The playfield.</param>
    public void Update(GameTime gameTime, PlayField playField)
    {
        if (!this.IsAlive())
            return;

        if (playField.RobotsFrozen())
            return;

        // A growing enforcer cannot move or shoot. It may finish growing on this tick, and then it moves at once.
        GrowIfDue(playField);
        if (!IsGrowing())
            MoveAndFire(playField);
    }

    /// <summary>Draws the enforcer: a growing animation frame while it grows, and the full-size one after that.</summary>
    /// <param name="spriteBatch">What the enforcer is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!this.IsAlive())
            return;

        _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the enforcer takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, CollisionSize.Width, CollisionSize.Height);
    }

    /// <summary>
    ///     The animation frame the enforcer is showing: one of the growing ones while it grows, and the full-size one
    ///     after that.
    /// </summary>
    /// <remarks>
    ///     The growing animation frames are the ROM's <c>ENGD1</c> to <c>ENGD5</c>. They are the second to the sixth in
    ///     the set.
    /// </remarks>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        if (!this.IsAlive() || !IsGrowing())
            return _textureSet.EnforcerTexture;

        var frame = Math.Clamp(GetGrowAnimationFrameIndex(), 0, _textureSet.EnforcerAnimationFrameTextures.Length - 2);
        return _textureSet.EnforcerAnimationFrameTextures[1 + frame];
    }

    /// <inheritdoc />
    /// <remarks>It is the animation frame showing now (<see cref="GetCurrentAnimationFrameTexture" />).</remarks>
    public Texture2D GetExplosionAnimationFrameTexture()
    {
        return GetCurrentAnimationFrameTexture();
    }

    /// <inheritdoc />
    /// <remarks>It is the same box as <see cref="GetBounds" />.</remarks>
    public Rectangle GetExplosionBounds()
    {
        return GetBounds();
    }

    /// <summary>Kills the enforcer at once. It has no death animation.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c>, routine <c>ENFKIL</c></item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_COLLISION_HANDLER</c> (<c>$1483</c>)</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.Enforcer));
    }

    /// <inheritdoc />
    /// <remarks>A enforcer has no way to face, so it only stands still.</remarks>
    public void Face(Direction8 way)
    {
    }

    /// <inheritdoc />
    public void RunOff(Direction8 way)
    {
        _runOff = new RunOffMotion(way);
    }

    /// <inheritdoc />
    /// <remarks>It has no walk, so it only moves.</remarks>
    public void UpdateRunningOff()
    {
        if (_runOff is null || !this.IsAlive())
            return;

        _position += _runOff.Step;
    }

    /// <summary>Which of the growing animation frames is showing, counting from 0, or -1 once the enforcer has grown.</summary>
    internal int GetGrowAnimationFrameIndex()
    {
        return IsGrowing() ? _growStep : -1;
    }

    /// <summary>Picks at random how many <see cref="Robotron2084.Core.ArcadeFrameTimer">beats</see> pass before the enforcer picks a new spot.</summary>
    private static int GetRandomNewDestinationBeats(Random random)
    {
        var beats = random.Next(NewDestinationBeatsMaxExclusive);
        return beats == 0 ? BeatsWhenCountdownIsZero : beats;
    }

    /// <summary>Takes a step of the growing when it is time for one. A grown enforcer is left alone.</summary>
    /// <param name="playField">The playfield.</param>
    private void GrowIfDue(PlayField playField)
    {
        if (IsGrowing() && _growArcadeFrameTimer.Tick(EnforcerTuning.GrowIntervalArcadeFrames))
            TakeGrowStep(playField);
    }

    /// <summary>What a grown enforcer does on a tick: it moves, acts on its beat and fires, each when it is time to.</summary>
    /// <param name="playField">The playfield.</param>
    private void MoveAndFire(PlayField playField)
    {
        if (_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce(playField);

        if (_beatArcadeFrameTimer.Tick(EnforcerTuning.BeatIntervalArcadeFrames))
            ActOnBeat(playField);

        if (--_ticksToFireBeat <= 0)
        {
            _ticksToFireBeat = EnforcerTuning.FireBeatIntervalTicks;
            FireIfDue(playField);
        }
    }

    /// <summary>
    ///     What the enforcer does on its <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see>. It counts down to
    ///     picking a new spot to head for.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c>, routine <c>ENFR1</c></item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>ENFORCER_AI</c> (<c>$139D</c>)</item>
    ///     </list>
    /// </remarks>
    private void ActOnBeat(PlayField playField)
    {
        if (--_newDestinationBeatsRemaining <= 0)
            PickDestination(playField);
    }

    /// <summary>
    ///     Counts down one fire beat towards the next shot. When the count runs out, the enforcer fires a spark, if there is
    ///     room for another on the screen.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRC11.ASM</c>, routines <c>ENFR1A</c> and <c>ENFSHT</c>. The arcade counts down on the
    ///             enforcer's ordinary beat; the port's slower one is not the arcade's (notes §164).
    ///         </item>
    ///         <item>Disassembly: <c>asm/robomame.asm</c> at <c>$13A6</c> and <c>CREATE_SPARK</c> (<c>$1404</c>)</item>
    ///     </list>
    /// </remarks>
    private void FireIfDue(PlayField playField)
    {
        if (--_fireBeatsRemaining > 0)
            return;

        _fireBeatsRemaining = GetRandomFireBeats(_random);
        if (playField.MidWaveSpawners.SparkSpawner.CanSpawn())
            // The spark is aimed at the place where the Player is now.
            playField.MidWaveSpawners.SparkSpawner.Spawn(_position, playField.PlayfieldPlayers.GetNearestPlayerPosition(_position));
    }

    /// <summary>
    ///     Picks at random how many fire beats the enforcer waits before its next shot. The pick is the arcade's own (see
    ///     <see cref="ArcadeRandom" />), which gives longer waits more often than an even spread would.
    /// </summary>
    private int GetRandomFireBeats(Random random)
    {
        return ArcadeRandom.PickUpTo(random, _fireIntervalBeats);
    }

    /// <summary>True while the enforcer is still growing, when it must not move or shoot.</summary>
    private bool IsGrowing()
    {
        return _growStep < EnforcerTuning.GrowSteps;
    }

    /// <summary>Makes one move, as long as it stays inside the wall (see <see cref="ObjectMover" />).</summary>
    /// <param name="playField">The playfield, whose walls the enforcer stays inside.</param>
    private void MoveOnce(PlayField playField)
    {
        (_position, _remainderSubpixels) = ObjectMover.Move(_position, _remainderSubpixels, _velocitySubpixels, CollisionSize,
            playField.PlayfieldWall.PlayfieldBounds);
    }

    /// <summary>
    ///     Picks a random spot near the player for the enforcer to head for, and how long until it picks again. The further
    ///     away the spot is, the faster the enforcer goes.
    /// </summary>
    /// <param name="playField">The playfield, which says where the player and the walls are.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRC11.ASM</c> <c>ENFNV</c>.</item>
    ///         <item>Disassembly: <c>PICK_ENFORCER_DESTINATION</c> (<c>$13B5</c>). Distances are whole columns and rows.</item>
    ///     </list>
    /// </remarks>
    private void PickDestination(PlayField playField)
    {
        _newDestinationBeatsRemaining = GetRandomNewDestinationBeats(_random);

        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        var playerPosition = playField.PlayfieldPlayers.GetNearestPlayerPosition(_position);
        var column = GetDestinationColumn(ScreenSize.ToWholeColumns(playerPosition.X - bounds.X)
                                          + _random.Next(DestinationZoneColumns) - (DestinationZoneColumns / 2));
        var row = GetDestinationRow(ScreenSize.ToWholeRows(playerPosition.Y - bounds.Y)
                                    + _random.Next(DestinationZoneRows) - (DestinationZoneRows / 2),
            ScreenSize.ToWholeRows(bounds.Height) - 1);

        var columnsToGo = column - ScreenSize.ToWholeColumns(_position.X - bounds.X);
        var rowsToGo = row - ScreenSize.ToWholeRows(_position.Y - bounds.Y);
        _velocitySubpixels = new IntVector2(ScreenSize.ToPortPixelsFromColumns(columnsToGo),
            ScreenSize.ToPortPixelsFromArcadePixels(rowsToGo)) * ApproachSubpixelsPerPixel;
    }

    /// <summary>Keeps the spot the enforcer heads for from being just past the left wall. Nothing stops it being past the right wall.</summary>
    /// <param name="column">The spot's column, counting from 0 at the left wall.</param>
    /// <remarks>
    ///     Disassembly: <c>$13C2</c> to <c>$13D4</c>. The test for the right wall looks at a register that is always 0, so it
    ///     never does anything.
    /// </remarks>
    internal static int GetDestinationColumn(int column)
    {
        if (column <= -ColumnsLeftOfWallBeforeWrap)
            return column + ColumnByteValues;

        return Math.Max(column, 0);
    }

    /// <summary>Keeps the spot the enforcer heads for between the top row and the bottom row.</summary>
    /// <param name="row">The spot's row, counting from 0 at the top wall.</param>
    /// <param name="lastRow">The row next to the bottom wall.</param>
    /// <remarks>Disassembly: <c>$13E6</c> to <c>$13F8</c>.</remarks>
    internal static int GetDestinationRow(int row, int lastRow)
    {
        if (row > lastRow || row < -RowsAboveTopWallKeptAtTop)
            return lastRow;

        return Math.Max(row, 0);
    }

    /// <summary>
    ///     Shows the next animation frame of the growing. When there are no more, the enforcer picks where to go and is due a
    ///     <see cref="Robotron2084.Core.ArcadeFrameTimer">beat</see> at once.
    /// </summary>
    /// <param name="playField">The playfield.</param>
    /// <remarks>Disassembly: <c>ENFORCER_SPAWN_COMPLETE</c> (<c>$1398</c>), which runs straight on into <c>ENFORCER_AI</c>.</remarks>
    private void TakeGrowStep(PlayField playField)
    {
        _growStep++;
        if (IsGrowing())
            return;

        PickDestination(playField);
        _beatArcadeFrameTimer = ArcadeFrameTimer.CreateDue(EnforcerTuning.BeatIntervalArcadeFrames);
    }
}
