using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Tuning;

namespace Robotron2084.States.Attract;

/// <summary>
///     The PHONY PLAYER for the attract demo (notes §94.3) — the port's
///     stand-in for the arcade's OS-ROM auto-play, which drives the game by writing
///     the fake joystick/fire bytes into ATRSW2/ATRSW3 ($14/$15). The OS ROM is
///     disassembly-only and its writer is not decoded in <c>robomame.asm</c>, so
///     this is an EXPLICITLY-LABELLED PLACEHOLDER, not an arcade claim:
///     <list type="bullet">
///         <item>
///             when a robot is within <c>DemoThreatDistanceArcadePixels</c> the player
///             runs AWAY from it (steering around the walls);
///         </item>
///         <item>
///             otherwise it drifts toward its resting position: the field centre when it plays alone, and the middle of its
///             own half when there are two, so that they do not stand on top of each other;
///         </item>
///         <item>
///             it fires at the nearest robot while one is within
///             <c>DemoFireRangeArcadePixels</c>;
///         </item>
///         <item>
///             one tick in <c>DemoStutterChanceDenominator</c> it pauses (a human
///             look, and it lets the demo settle into different shapes run to run);
///         </item>
///         <item>
///             a new direction must win <c>DemoDirectionSwitchTicks</c> ticks in a row
///             before the stick follows it — the raw flee direction flips almost every tick
///             and the arcade resets the walk animation on every facing change, so without
///             the hysteresis the demo's man twitches instead of walking (notes §97.5).
///         </item>
///     </list>
///     All motion is 8-way/integer, per the port's policy. The demo state binds the
///     current field each tick (<see cref="Bind" />) and then polls — the field must
///     be bound before <see cref="Poll" /> is called.
/// </summary>
public sealed class DemoPlayerInputSource : IPlayerInputSource
{
    private readonly int _playerIndex;
    private readonly Random _random;
    private int _directionVotes;
    private IntVector2 _heldMove;
    private int _holdTicks;
    private PlayField? _playField;

    /// <summary>Creates the phony player.</summary>
    /// <param name="random">Where its random numbers come from.</param>
    /// <param name="playerNumber">Which player on the playfield it drives: 1 or 2.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playerNumber" /> is less than 1.</exception>
    public DemoPlayerInputSource(Random random, int playerNumber = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(playerNumber, 1);

        _random = random;
        _playerIndex = playerNumber - 1;
    }

    /// <summary>Attaches the field this poll will reason about (the demo state calls it every tick).</summary>
    public void Bind(PlayField playField)
    {
        _playField = playField;
    }

    public PlayerInputState Poll()
    {
        if (_playField is not { } playField || !playField.Players[_playerIndex].IsAlive())
            return new PlayerInputState(IntVector2.Zero, false);

        var position = playField.Players[_playerIndex].Position;
        var nearest = playField.PlayfieldEntities.GetNearestLivingRobotPosition(position);
        var move = GetRandomlyStutteredMove(HoldDirection(ChooseDirection(playField, position, nearest)));

        // Fire at the nearest robot in range; the aim stick points at it so the
        // port's facing-follow fire rule never overrides the AI's aim.
        if (nearest is { } target && IsInFireRange(target, position))
        {
            // 8-way digital: exactly -1/0/1 per component (PlayerInputState contract).
            IntVector2 aim = new(Math.Sign(target.X - position.X), Math.Sign(target.Y - position.Y));
            return new PlayerInputState(move, aim, true);
        }

        return new PlayerInputState(move, false);
    }

    /// <summary>Gets the move to make this tick: now and then the demo's player stands still for one.</summary>
    /// <param name="move">The move the stick is held in.</param>
    private IntVector2 GetRandomlyStutteredMove(IntVector2 move)
    {
        if (move != IntVector2.Zero && _random.Next(AttractTuning.DemoStutterChanceDenominator) == 0)
            return IntVector2.Zero;

        return move;
    }

    private static bool IsInFireRange(IntVector2 target, IntVector2 position)
    {
        var distance = Math.Abs(target.X - position.X) + Math.Abs(target.Y - position.Y);
        return distance < ScreenSize.ToPortPixelsFromArcadePixels(AttractTuning.DemoFireRangeArcadePixels);
    }

    /// <summary>Picks this tick's raw direction: flee a robot inside the threat distance, else drift to the resting position.</summary>
    /// <param name="playField">The bound playfield.</param>
    /// <param name="position">The player's position.</param>
    /// <param name="nearest">The nearest living robot, if any.</param>
    /// <returns>The raw 8-way direction, before hysteresis.</returns>
    private IntVector2 ChooseDirection(PlayField playField, IntVector2 position, IntVector2? nearest)
    {
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        IntVector2 centre = new(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));

        // A robot past the threat distance is ignored for movement — the drift stays.
        if (nearest is { } robot)
        {
            var dx = position.X - robot.X;
            var dy = position.Y - robot.Y;
            if (Math.Abs(dx) + Math.Abs(dy) <
                ScreenSize.ToPortPixelsFromArcadePixels(AttractTuning.DemoThreatDistanceArcadePixels))
                return SteerClearOfWalls(new IntVector2(Math.Sign(dx), Math.Sign(dy)), position, bounds, centre);
        }

        var restingPosition = new IntVector2(GetRestingX(bounds, playField.Players.Count), centre.Y);
        return new IntVector2(Math.Sign(restingPosition.X - position.X), Math.Sign(restingPosition.Y - position.Y));
    }

    /// <summary>Gets how far across the player rests: the middle of their share of the playfield, which is divided evenly between the players.</summary>
    /// <param name="playfieldBounds">The playfield interior.</param>
    /// <param name="playerCount">How many players are on the playfield. One alone has all of it, so rests in the middle.</param>
    private int GetRestingX(Rectangle playfieldBounds, int playerCount)
    {
        var halfSharesFromLeft = (_playerIndex * 2) + 1;
        return playfieldBounds.X + (playfieldBounds.Width * halfSharesFromLeft / (playerCount * 2));
    }

    /// <summary>
    ///     If the flee direction would push the player into a wall they are already
    ///     close to, bend that component toward the field centre instead.
    /// </summary>
    private static IntVector2 SteerClearOfWalls(IntVector2 move, IntVector2 position, Rectangle bounds,
        IntVector2 centre)
    {
        move = SteerClearOnX(move, position, bounds, centre);
        move = SteerClearOnY(move, position, bounds, centre);

        return new IntVector2(
            Math.Clamp(move.X, DirectionSigns.Left, DirectionSigns.Right),
            Math.Clamp(move.Y, DirectionSigns.Up, DirectionSigns.Down));
    }

    /// <summary>Bends the X component toward the centre when the flee heads into the left or right wall.</summary>
    /// <param name="move">The flee direction.</param>
    /// <param name="position">The player's position.</param>
    /// <param name="bounds">The playfield interior.</param>
    /// <param name="centre">The field's centre, which the bend is toward.</param>
    /// <returns>The direction, with its X component bent when it was heading into a wall.</returns>
    private static IntVector2 SteerClearOnX(IntVector2 move, IntVector2 position, Rectangle bounds, IntVector2 centre)
    {
        var clearance = ScreenSize.ToPortPixelsFromArcadePixels(AttractTuning.DemoWallClearanceArcadePixels);
        var headingIntoWall = (move.X < 0 && position.X < bounds.X + clearance)
                              || (move.X > 0 && position.X > bounds.Right - clearance);

        if (!headingIntoWall)
            return move;

        var bendX = DirectionSigns.Left;
        var isCentreToTheRight = centre.X >= position.X;
        if (isCentreToTheRight)
            bendX = DirectionSigns.Right;

        return move + new IntVector2(bendX, 0);
    }

    /// <summary>Bends the Y component toward the centre when the flee heads into the top or bottom wall.</summary>
    /// <param name="move">The flee direction.</param>
    /// <param name="position">The player's position.</param>
    /// <param name="bounds">The playfield interior.</param>
    /// <param name="centre">The field's centre, which the bend is toward.</param>
    /// <returns>The direction, with its Y component bent when it was heading into a wall.</returns>
    private static IntVector2 SteerClearOnY(IntVector2 move, IntVector2 position, Rectangle bounds, IntVector2 centre)
    {
        var clearance = ScreenSize.ToPortPixelsFromArcadePixels(AttractTuning.DemoWallClearanceArcadePixels);
        var headingIntoWall = (move.Y < 0 && position.Y < bounds.Y + clearance)
                              || (move.Y > 0 && position.Y > bounds.Bottom - clearance);

        if (!headingIntoWall)
            return move;

        var bendY = DirectionSigns.Up;
        var isCentreBelow = centre.Y >= position.Y;
        if (isCentreBelow)
            bendY = DirectionSigns.Down;

        return move + new IntVector2(0, bendY);
    }

    /// <summary>Applies the stick hysteresis and returns the direction the stick actually holds.</summary>
    /// <param name="move">This tick's raw direction.</param>
    /// <returns>The held direction.</returns>
    /// <remarks>
    ///     Notes §97.5: the raw flee direction flipped on ~75% of ticks, and the arcade resets the
    ///     walk animation on every facing change, so the demo's man twitched instead of walking. A
    ///     direction must win <c>DemoDirectionSwitchTicks</c> ticks in a row before the stick follows it.
    /// </remarks>
    private IntVector2 HoldDirection(IntVector2 move)
    {
        if (move == _heldMove)
            _directionVotes = 0;
        else
            AdoptDirectionIfDue(move);

        if (_holdTicks > 0)
            _holdTicks--;

        return _heldMove;
    }

    /// <summary>Counts a tick's vote for a new direction, and holds it once it has won enough of them in a row.</summary>
    /// <param name="move">The new direction.</param>
    private void AdoptDirectionIfDue(IntVector2 move)
    {
        // An empty stick is "no decision yet", not a direction to defend, so the
        // first move (and the first stop) is adopted at once.
        var isStickEmpty = _heldMove == IntVector2.Zero;
        if (!isStickEmpty && (_holdTicks > 0 || ++_directionVotes < AttractTuning.DemoDirectionSwitchTicks))
            return;

        _heldMove = move;
        _directionVotes = 0;
        _holdTicks = AttractTuning.DemoDirectionHoldTicks;
        if (move == IntVector2.Zero)
            _holdTicks = 0;
    }
}
