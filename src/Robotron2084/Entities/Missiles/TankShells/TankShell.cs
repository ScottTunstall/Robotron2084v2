using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Tanks;
using Robotron2084.Entities.Extensions;
using Robotron2084.Events;
using Robotron2084.Events.Models;
using Robotron2084.Graphics;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Tuning;

namespace Robotron2084.Entities.Missiles.TankShells;

/// <summary>A shell fired by a tank. It is aimed once, then flies straight, bouncing off the walls until it fizzles out.</summary>
/// <seealso cref="Tank" />
/// <seealso cref="Playfield.PlayField" />
/// <remarks>
///     It moves steadily, and has a <see cref="ArcadeFrameTimer">beat</see> every few moves. <see cref="_moveArcadeFrameTimer" /> says when it is time for the next move, and <see cref="_beatArcadeFrameTimer" /> when
///     it is time for the next <see cref="ArcadeFrameTimer">beat</see>.
///     <list type="bullet">
///         <item>
///             Original source: <c>RRTK4.ASM</c>: <c>TNKFIR</c> (aiming and speed), <c>SHELL</c> (each <see cref="ArcadeFrameTimer">beat</see>,
///             bouncing and fizzling) and <c>SHLKIL</c>
///         </item>
///         <item>
///             Disassembly: <c>asm/robomame.asm</c>: <c>CREATE_TANK_SHELL</c> (<c>$4E46</c>),
///             <c>MAKE_TANK_SHELL_BOUNCE_IF_HITS_BORDER_WALL</c> (<c>$4F94</c>)
///         </item>
///     </list>
///     Half the shots are
///     aimed at the player, give or take a miss. The other half are aimed at a wall so that they bounce back
///     across the field. A shell's speed grows with the gap to its target and with the wave's shell setting.
///     Sideways distances are in columns and up-and-down distances in rows, as in the ROM.
///     <para>
///         Announces <see cref="GameEventKind.EnemyKilled" /> (for a <see cref="EnemyKind.TankShell" />) to the <see cref="IGameEvents" /> it is given, when it is killed. It announces nothing when it fizzles out.
///     </para>
/// </remarks>
public sealed class TankShell : IEntity, IAnimationFrameSource, IRemovable
{
    /// <summary>How tall the shell is, in port pixels.</summary>
    private static readonly int BoxHeight =
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TankShellCollisionSize.Height);

    /// <summary>How wide the shell is, in port pixels.</summary>
    private static readonly int BoxWidth =
        ScreenSize.ToPortPixelsFromArcadePixels(CollisionSizes.TankShellCollisionSize.Width);

    /// <summary>One column, in port pixels.</summary>
    private static readonly int ColumnPixels = ScreenSize.ToPortPixelsFromColumns(1);

    /// <summary>One row, in port pixels.</summary>
    private static readonly int RowPixels = ScreenSize.ToPortPixelsFromArcadePixels(1);

    private readonly ArcadeFrameTimer _beatArcadeFrameTimer = new();
    private readonly IGameEvents _gameEvents;
    private readonly ArcadeFrameTimer _moveArcadeFrameTimer = new();
    private readonly Rectangle _playfieldBounds;
    private readonly TextureSet _textureSet;

    /// <summary><see cref="ArcadeFrameTimer">Beats</see> left before the shell fizzles out.</summary>
    private int _lifeBeatsRemaining;

    private IntVector2 _position;

    /// <summary>
    ///     The fraction of a pixel left over from the last move, in 256ths of a pixel. A shell held against a wall can stop
    ///     for good if it goes less than a pixel on each move, as it can in the arcade.
    /// </summary>
    private IntVector2 _remainderSubpixels;

    /// <summary>How far the shell goes on each move: sideways in 256ths of a column, and up or down in 256ths of a row.</summary>
    private IntVector2 _velocity;

    /// <summary>
    ///     Makes a shell. It starts a column to the right of the given position and is aimed once, at the player or at a
    ///     wall.
    /// </summary>
    /// <param name="entityParams">
    ///     What the shell shares with the rest of the game: its sprites, where it announces what happens to it, and its random numbers. The random numbers: they pick what the shell is aimed at, how far the aim is off, and how long the shell lasts.
    /// </param>
    /// <param name="position">The top-left corner of the tank that fired it, in port pixels.</param>
    /// <param name="aim">What the shell is aimed with: where the player is, how fast shells go on this wave, and where the walls are.</param>
    public TankShell(
        EntityParams entityParams,
        IntVector2 position,
        TankShellAimParams aim)
    {
        _textureSet = entityParams.TextureSet;
        _gameEvents = entityParams.GameEvents;
        _playfieldBounds = aim.PlayfieldBounds;
        _position = position +
                    new IntVector2(ScreenSize.ToPortPixelsFromColumns(TankShellTuning.StartOffsetColumns), 0);
        var isReboundShot = entityParams.Random.Next(TankShellTuning.ShotTypeRandomRange) >= TankShellTuning.ReboundRandomAtOrAbove;
        if (isReboundShot)
            _velocity = GetReboundVelocity(aim.PlayerPosition, aim.ShellSpeed, entityParams.Random);
        else
            _velocity = GetAimedVelocity(aim.PlayerPosition, aim.ShellSpeed, entityParams.Random);

        _lifeBeatsRemaining = TankShellTuning.LifeBaseBeats + entityParams.Random.Next(TankShellTuning.LifeExtraBeatsMaxExclusive);
    }

    /// <summary>True when this <see cref="ArcadeClock.PortTicksPerSecond">tick</see>'s <see cref="ArcadeFrameTimer">beat</see> bounced the shell off a wall, so the bounce sound can be played.</summary>
    public bool BouncedThisUpdate { get; private set; }

    /// <summary>Alive until it fizzles out or is shot, then dead at once. A shell has no death animation.</summary>
    public EntityLifeState LifeState { get; private set; } = EntityLifeState.Alive;

    /// <summary>Where the shell's top-left corner is.</summary>
    public IntVector2 Position => _position;

    /// <summary>How far the shell goes sideways on each move, in 256ths of a column.</summary>
    internal int VelocityX => _velocity.X;

    /// <summary>How far the shell goes up or down on each move, in 256ths of a row.</summary>
    internal int VelocityY => _velocity.Y;

    /// <summary>
    ///     Runs one <see cref="ArcadeClock.PortTicksPerSecond">tick</see> of the shell. It moves
    ///     steadily, separately from its <see cref="ArcadeFrameTimer">beat</see>.
    /// </summary>
    /// <param name="gameTime">Not used. The shell counts <see cref="ArcadeClock.PortTicksPerSecond">ticks</see>.</param>
    /// <param name="playField">Not used.</param>
    /// <remarks>
    ///     Every few moves it has a <see cref="ArcadeFrameTimer">beat</see>, when it bounces off a wall
    ///     or counts down its life.
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRTK4.ASM</c> <c>SHELL</c>. The moving is done by the routine that moves
    ///             every moving object, in <c>RRS22.ASM</c> (<c>OPB80</c>)
    ///         </item>
    ///         <item>Disassembly: <c>MAKE_TANK_SHELL_BOUNCE_IF_HITS_BORDER_WALL</c> (<c>$4F94</c>)</item>
    ///     </list>
    /// </remarks>
    public void Update(GameTime gameTime, PlayField playField)
    {
        BouncedThisUpdate = false;

        if (!this.IsAlive())
            return;

        if (_moveArcadeFrameTimer.Tick(ArcadeClock.MoveIntervalArcadeFrames))
            MoveOnce();
        if (_beatArcadeFrameTimer.Tick(TankShellTuning.BeatIntervalArcadeFrames))
            ActOnBeat();
    }

    /// <summary>Draws the shell. It is drawn at its own size and never flashes.</summary>
    /// <param name="spriteBatch">What the shell is drawn with.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (this.IsAlive())
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, GetCurrentAnimationFrameTexture(), GetBounds(), Color.White);
    }

    /// <summary>The box the shell takes up on the screen.</summary>
    public Rectangle GetBounds()
    {
        return new Rectangle(_position.X, _position.Y, BoxWidth, BoxHeight);
    }

    /// <summary>The shell's one animation frame. It never flashes.</summary>
    public Texture2D GetCurrentAnimationFrameTexture()
    {
        return _textureSet.TankShellTexture;
    }

    /// <summary>Takes the shell off the field at once.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SHLKIL</c>.</item>
    ///         <item>Disassembly: <c>SHELL_COLLISION_HANDLER</c> (<c>$4FD5</c>).</item>
    ///     </list>
    /// </remarks>
    public void Kill()
    {
        if (!this.IsAlive())
            return;

        LifeState = EntityLifeState.Dead;
        _gameEvents.Raise(new GameEvent(GameEventKind.EnemyKilled, Position, EnemyKind.TankShell));
    }

    /// <summary>
    ///     Works out how fast an aimed shot goes, either sideways or up-and-down. The bigger the gap to the target and
    ///     the bigger the wave's shell setting, the faster it goes.
    /// </summary>
    /// <param name="gap">
    ///     The gap from the shell to the target, in columns or rows. Negative means the target is to the left or
    ///     above.
    /// </param>
    /// <param name="shellSpeed">The wave's shell setting.</param>
    /// <returns>How far the shell goes on each move, in 256ths of a column or of a row.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRTK4.ASM</c> <c>TNKF2</c> to <c>TNKF4</c>. A gap to the left or above
    ///             becomes one less than minus the speed, as in the ROM.
    ///         </item>
    ///         <item>Disassembly: <c>CREATE_TANK_SHELL</c> (<c>$4E46</c>) from <c>$4E8F</c> to <c>$4EA9</c>.</item>
    ///     </list>
    /// </remarks>
    internal static int GetAimedSpeed(int gap, int shellSpeed)
    {
        var distance = Math.Min(Math.Abs(gap), byte.MaxValue);
        var scaled = distance * shellSpeed / TankShellTuning.AimedSpeedDivisor;
        var isMovingForwards = gap >= 0;
        if (isMovingForwards)
            return scaled * TankShellTuning.AimedSpeedMultiplier;

        return -(scaled + 1) * TankShellTuning.AimedSpeedMultiplier;
    }

    /// <summary>
    ///     Speeds up a shot that is aimed at a wall. Its speed is doubled again and again until it is fast enough, either
    ///     sideways or up-and-down.
    /// </summary>
    /// <param name="velocity">
    ///     The starting speed: sideways in 256ths of a column for each move, and up or down in 256ths of a
    ///     row.
    /// </param>
    /// <param name="shellSpeed">The wave's shell setting, which sets how fast is fast enough.</param>
    /// <returns>The speed after doubling.</returns>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>TRBXY</c> to <c>TRBXYL</c>.</item>
    ///         <item>Disassembly: <c>CREATE_TANK_SHELL</c> (<c>$4E46</c>) from <c>$4F3F</c> to <c>$4F7E</c>.</item>
    ///     </list>
    /// </remarks>
    internal static IntVector2 GetBoostedVelocity(IntVector2 velocity, int shellSpeed)
    {
        var floor = shellSpeed * TankShellTuning.ReboundFloorFactor / TankShellTuning.AimedSpeedDivisor *
                    TankShellTuning.ReboundFloorMultiplier;
        var sidewaysLow = -floor - 1;
        var sidewaysHigh = floor;
        var upAndDownLow = TankShellTuning.ReboundUpAndDownFloorFactor * sidewaysLow;
        var upAndDownHigh = ~upAndDownLow;

        for (var doublings = 0; doublings < TankShellTuning.ReboundMaxDoublings; doublings++)
        {
            if (IsOutside(velocity.X, sidewaysLow, sidewaysHigh) || IsOutside(velocity.Y, upAndDownLow, upAndDownHigh))
                break;

            velocity = new IntVector2(velocity.X * 2, velocity.Y * 2);
        }

        return velocity;
    }

    /// <summary>Says whether a speed is at or past either of two limits, which makes it fast enough.</summary>
    /// <param name="speed">The speed, which is negative for left or up.</param>
    /// <param name="low">The limit for left or up.</param>
    /// <param name="high">The limit for right or down.</param>
    /// <returns>True when the speed is not between the limits.</returns>
    private static bool IsOutside(int speed, int low, int high)
    {
        return speed <= low || speed >= high;
    }

    /// <summary>Divides, rounding towards the lower number.</summary>
    /// <param name="value">The number to divide, which may be negative.</param>
    /// <param name="divisor">The number to divide by.</param>
    private static int GetQuotientRoundedDown(int value, int divisor)
    {
        return (int)Math.Floor(value / (double)divisor);
    }

    /// <summary>
    ///     Runs one <see cref="ArcadeFrameTimer">beat</see>. The shell bounces if its next move would hit
    ///     a wall.
    /// </summary>
    /// <remarks>
    ///     Otherwise it counts down its life.
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>SHELL</c>, <c>XVNEG</c> and <c>YVNEG</c>.</item>
    ///         <item>
    ///             Disassembly: <c>MAKE_TANK_SHELL_BOUNCE_IF_HITS_BORDER_WALL</c> (<c>$4F94</c>),
    ///             <c>TANK_SHELL_BOUNCE_HORIZONTAL</c> (<c>$4FC1</c>) and <c>TANK_SHELL_BOUNCE_VERTICAL</c>
    ///             (<c>$4FC7</c>). A <see cref="ArcadeFrameTimer">beat</see> that bounces the shell does not count down its life, and a sideways
    ///             bounce skips the up-and-down check.
    ///         </item>
    ///     </list>
    /// </remarks>
    private void ActOnBeat()
    {
        var next = GetNextPosition();
        if (!WallLimits.IsClearOfWall(_playfieldBounds, new Rectangle(next.X, _playfieldBounds.Y, BoxWidth, BoxHeight)))
        {
            _velocity = new IntVector2(~_velocity.X, _velocity.Y);
            BouncedThisUpdate = true;
            return;
        }

        if (!WallLimits.IsClearOfWall(_playfieldBounds, new Rectangle(_playfieldBounds.X, next.Y, BoxWidth, BoxHeight)))
        {
            _velocity = new IntVector2(_velocity.X, ~_velocity.Y);
            BouncedThisUpdate = true;
            return;
        }

        if (--_lifeBeatsRemaining <= 0)
            LifeState = EntityLifeState.Dead;
    }

    /// <summary>Works out the starting speed of a shot aimed at the player, give or take a miss.</summary>
    /// <param name="playerPosition">The top-left corner of the player, in port pixels.</param>
    /// <param name="shellSpeed">The wave's shell setting.</param>
    /// <param name="random">Where the misses come from.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>TNKF1</c> to <c>TNKF6</c>.</item>
    ///         <item>Disassembly: <c>CREATE_TANK_SHELL</c> (<c>$4E46</c>) from <c>$4E7F</c> to <c>$4ECE</c>.</item>
    ///     </list>
    /// </remarks>
    private IntVector2 GetAimedVelocity(IntVector2 playerPosition, int shellSpeed, Random random)
    {
        var playerColumn = GetQuotientRoundedDown(playerPosition.X, ColumnPixels);
        var playerRow = GetQuotientRoundedDown(playerPosition.Y, RowPixels);
        var missColumns = random.Next(2 * TankShellTuning.AimMissRange) - TankShellTuning.AimMissRange;
        var missRows = random.Next(2 * TankShellTuning.AimMissRange) - TankShellTuning.AimMissRange;

        var columnsFromLeftWall = playerColumn - GetQuotientRoundedDown(_playfieldBounds.X, ColumnPixels);
        if (columnsFromLeftWall < TankShellTuning.NoSidewaysMissColumnsFromLeftWall)
            missColumns = 0;

        var gapColumns = playerColumn + missColumns - GetQuotientRoundedDown(_position.X, ColumnPixels);
        var gapRows = playerRow + missRows - GetQuotientRoundedDown(_position.Y, RowPixels);
        return new IntVector2(GetAimedSpeed(gapColumns, shellSpeed), GetAimedSpeed(gapRows, shellSpeed));
    }

    /// <summary>
    ///     Works out how far the shell goes on its next move, in 256ths of a pixel, counting the fraction left over from
    ///     the last move.
    /// </summary>
    private IntVector2 GetNextMoveSubpixels()
    {
        return new IntVector2(
            _remainderSubpixels.X + (_velocity.X * ColumnPixels),
            _remainderSubpixels.Y + (_velocity.Y * RowPixels));
    }

    /// <summary>
    ///     Works out where the shell will be after its next move, from its speed and the fraction left over from the last
    ///     move.
    /// </summary>
    private IntVector2 GetNextPosition()
    {
        var subpixels = GetNextMoveSubpixels();
        return new IntVector2(
            _position.X + GetQuotientRoundedDown(subpixels.X, ScreenSize.SubpixelsPerPixel),
            _position.Y + GetQuotientRoundedDown(subpixels.Y, ScreenSize.SubpixelsPerPixel));
    }

    /// <summary>Works out the starting speed of a shot aimed at a wall, so that it bounces back across the field.</summary>
    /// <param name="playerPosition">The top-left corner of the player, in port pixels.</param>
    /// <param name="shellSpeed">The wave's shell setting.</param>
    /// <param name="random">Where the shot's direction and misses come from.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRTK4.ASM</c> <c>TNKFRB</c>, <c>TRBY</c> and <c>TRBXY</c>.</item>
    ///         <item>
    ///             Disassembly: <c>CREATE_TANK_SHELL</c> (<c>$4E46</c>) from <c>$4ED4</c> to <c>$4F7E</c>. Seven
    ///             times in eight the shot goes for the wall on the player's own side of the field; the other
    ///             time it goes for the far wall.
    ///         </item>
    ///     </list>
    /// </remarks>
    private IntVector2 GetReboundVelocity(IntVector2 playerPosition, int shellSpeed, Random random)
    {
        var shellCell = GetCell(_position.X, _position.Y);
        var playerCell = GetCell(playerPosition.X, playerPosition.Y);
        var aimAtTopOrBottom = random.Next(2) == 1;
        var farSide = random.Next(TankShellTuning.ReboundSideRandomRange) == TankShellTuning.ReboundFarSideRandom;
        IntVector2 targetCell;
        if (aimAtTopOrBottom)
            targetCell = GetTopOrBottomTargetCell(shellCell, playerCell, farSide, random);
        else
            targetCell = GetSideTargetCell(shellCell, playerCell, farSide, random);

        return GetBoostedVelocity(targetCell - shellCell, shellSpeed);
    }

    /// <summary>Gets the spot on the top or bottom wall that a shot is aimed at: about half way from the shell to the player.</summary>
    /// <param name="shellCell">The shell's column and row.</param>
    /// <param name="playerCell">The player's column and row.</param>
    /// <param name="isFarSide">True to aim at the wall the player is further from.</param>
    /// <param name="random">How far the aim is out.</param>
    /// <returns>The spot's column and row.</returns>
    private IntVector2 GetTopOrBottomTargetCell(IntVector2 shellCell, IntVector2 playerCell, bool isFarSide, Random random)
    {
        var missColumns = random.Next(2 * TankShellTuning.ReboundWidthMissRange) - TankShellTuning.ReboundWidthMissRange;
        var targetColumn = GetQuotientRoundedDown(missColumns + shellCell.X + playerCell.X, 2);
        var topRow = GetQuotientRoundedDown(_playfieldBounds.Y, RowPixels);
        var bottomRow = GetQuotientRoundedDown(_playfieldBounds.Bottom, RowPixels);
        var playerInBottomHalf = playerCell.Y >= (topRow + bottomRow) / 2;
        var aimsAtBottomRow = playerInBottomHalf != isFarSide;
        if (!aimsAtBottomRow)
            return new IntVector2(targetColumn, topRow);

        return new IntVector2(targetColumn, bottomRow - 1); // The last row inside the wall (ROM: $4F1E).
    }

    /// <summary>Gets the spot on the left or right wall that a shot is aimed at: about half way from the shell to the player.</summary>
    /// <param name="shellCell">The shell's column and row.</param>
    /// <param name="playerCell">The player's column and row.</param>
    /// <param name="isFarSide">True to aim at the wall the player is further from.</param>
    /// <param name="random">How far the aim is out.</param>
    /// <returns>The spot's column and row.</returns>
    private IntVector2 GetSideTargetCell(IntVector2 shellCell, IntVector2 playerCell, bool isFarSide, Random random)
    {
        var missRows = random.Next(2 * TankShellTuning.ReboundHeightMissRange) - TankShellTuning.ReboundHeightMissRange;
        var targetRow = GetQuotientRoundedDown(missRows + shellCell.Y + playerCell.Y, 2);
        var leftColumn = GetQuotientRoundedDown(_playfieldBounds.X, ColumnPixels);
        var rightColumn = GetQuotientRoundedDown(_playfieldBounds.Right, ColumnPixels);
        var playerInRightHalf = playerCell.X >= (leftColumn + rightColumn) / 2;
        var aimsAtRightColumn = playerInRightHalf != isFarSide;
        if (!aimsAtRightColumn)
            return new IntVector2(leftColumn, targetRow);

        return new IntVector2(rightColumn - 1, targetRow); // The last column inside the wall (ROM: $4EF5).
    }

    /// <summary>Gets the column and row that a point is in, counting from the corner of the screen.</summary>
    /// <param name="x">How far across the point is, in port pixels.</param>
    /// <param name="y">How far down the point is, in port pixels.</param>
    /// <returns>The column and the row.</returns>
    private static IntVector2 GetCell(int x, int y)
    {
        return new IntVector2(GetQuotientRoundedDown(x, ColumnPixels), GetQuotientRoundedDown(y, RowPixels));
    }

    /// <summary>Makes one move, as long as it stays inside the wall (see <see cref="ObjectMover" />).</summary>
    private void MoveOnce()
    {
        var velocity = new IntVector2(_velocity.X * ColumnPixels, _velocity.Y * RowPixels);
        (_position, _remainderSubpixels) = ObjectMover.Move(_position, _remainderSubpixels, velocity, (BoxWidth, BoxHeight), _playfieldBounds);
    }
}
