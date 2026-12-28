using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Input;
using Robotron2084.Input.Models;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Models;
using Robotron2084.Session;
using Robotron2084.States.Attract;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>
///     (notes §94.3) The attract demo's phony player. The arcade's
///     real AI is the OS ROM's ATRSW2 writer (disassembly-only, undecoded), so
///     these tests pin the PLACEHOLDER's behaviour: flee close robots, fire on
///     robots in range, drift to the centre, never flee into a wall, and always
///     emit 8-way/integer directions.
/// </summary>
public sealed class DemoPlayerInputSourceTests
{
    private static readonly Rectangle FullBounds =
        new(ScreenSize.ToPortPixelsFromArcadePixels(20), ScreenSize.ToPortPixelsFromArcadePixels(20),
            ScreenSize.Width - ScreenSize.ToPortPixelsFromArcadePixels(40),
            ScreenSize.Height - ScreenSize.ToPortPixelsFromArcadePixels(40));

    [Fact]
    public void Poll_HoldsItsDirectionBeforeFollowingANewThreat()
    {
        var playField = EmptyField(FullBounds);
        var start = playField.Player.Position;
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(start +
                            new IntVector2(0, -ScreenSize.ToPortPixelsFromArcadePixels(30))); // above him → flee DOWN

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));
        demoPlayerInputSource.Bind(playField);

        // The first decision is adopted at once (an empty stick is not a direction).
        Assert.Equal(new IntVector2(0, 1), demoPlayerInputSource.Poll().MoveDirection);

        // Now the threat is on the other side of him, so the RAW flee direction is
        // UP. The stick must not follow it yet: the arcade RESETS the walk animation
        // on every facing change, and the raw direction flips against a moving field
        // — which is what left the demo's man twitching instead of walking (notes
        // §97.5). It may pause (the deliberate stutter), but it must not reverse.
        playField.Player.MoveTo(start + new IntVector2(0, -ScreenSize.ToPortPixelsFromArcadePixels(40)));

        for (var tick = 0; tick < AttractTuning.DemoDirectionHoldTicks; tick++)
            Assert.NotEqual(new IntVector2(0, -1), demoPlayerInputSource.Poll().MoveDirection);

        var move = IntVector2.Zero;
        for (var tick = 0;
             tick < AttractTuning.DemoDirectionHoldTicks + AttractTuning.DemoDirectionSwitchTicks + 2
             && move != new IntVector2(0, -1);
             tick++)
            move = demoPlayerInputSource.Poll().MoveDirection;

        Assert.Equal(new IntVector2(0, -1), move); // ...and eventually it does follow it
    }

    [Fact]
    public void Poll_NeverFleesIntoAWall()
    {
        // A small field so the player can be pushed close to the left wall.
        Rectangle small = new(0, 0, 200, 200);
        var leftMutableStick = new MutableStick { State = new PlayerInputState(new IntVector2(-1, 0), false) };
        var playField = EmptyFieldWithInput(small, leftMutableStick);

        var clearance = ScreenSize.ToPortPixelsFromArcadePixels(AttractTuning.DemoWallClearanceArcadePixels);
        while (playField.Player.Position.X >= clearance)
            playField.Update(new GameTime());

        // A robot on the CENTRE side of the player: fleeing it means running
        // into the left wall, which the demo must refuse.
        var player = playField.Player.Position;
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(player + new IntVector2(ScreenSize.ToPortPixelsFromArcadePixels(40), 0));

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));
        demoPlayerInputSource.Bind(playField);

        var playerInputState = demoPlayerInputSource.Poll();

        Assert.NotEqual(-1, playerInputState.MoveDirection.X);
        Assert.InRange(playerInputState.MoveDirection.X, -1, 1);
        Assert.InRange(playerInputState.MoveDirection.Y, -1, 1);
    }

    [Fact]
    public void Poll_WithACloseRobot_FleesItAndFiresAtIt()
    {
        var playField = EmptyField(FullBounds);
        var player = playField.Player.Position;
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(player +
                            new IntVector2(0,
                                -ScreenSize.ToPortPixelsFromArcadePixels(
                                    30))); // straight above, inside the threat distance

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));
        demoPlayerInputSource.Bind(playField);

        var playerInputState = demoPlayerInputSource.Poll();

        // Running straight down, away from it, and firing up at it.
        Assert.Equal(new IntVector2(0, 1), playerInputState.MoveDirection);
        Assert.Equal(new IntVector2(0, -1), playerInputState.ShootDirection);
        Assert.True(playerInputState.FireHeld);
    }

    [Fact]
    public void Poll_WithARobotOutOfRange_DriftsToCentreAndDoesNotFire()
    {
        var playField = EmptyField(FullBounds);
        playField.SkipWaveStart();

        // Walk the player off-centre with a plain fake stick, then hand the wheel to the demo.
        var leftMutableStick = new MutableStick { State = new PlayerInputState(new IntVector2(-1, 0), false) };
        playField = EmptyFieldWithInput(FullBounds, leftMutableStick);
        playField.SkipWaveStart();
        for (var i = 0; i < 40; i++)
            playField.Update(new GameTime());

        IntVector2 centre = new(playField.PlayfieldWall.PlayfieldBounds.X + playField.PlayfieldWall.PlayfieldBounds.Width / 2,
            playField.PlayfieldWall.PlayfieldBounds.Y + playField.PlayfieldWall.PlayfieldBounds.Height / 2);
        playField.Player.MoveTo(new IntVector2(playField.Player.Position.X, centre.Y));
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(new IntVector2(centre.X + ScreenSize.ToPortPixelsFromArcadePixels(120),
            centre.Y)); // well past the fire range

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));
        demoPlayerInputSource.Bind(playField);

        var playerInputState = demoPlayerInputSource.Poll();

        Assert.Equal(1, playerInputState.MoveDirection.X); // back toward the centre
        Assert.Equal(0, playerInputState.MoveDirection.Y);
        Assert.False(playerInputState.FireHeld);
    }

    [Fact]
    public void Poll_WithNoRobots_IsIdleAndNotFiring()
    {
        var playField = EmptyField(FullBounds);
        var centre = playField.PlayfieldWall.PlayfieldBounds.Center;
        playField.Player.MoveTo(new IntVector2(centre.X, centre.Y));

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));
        demoPlayerInputSource.Bind(playField);

        var playerInputState = demoPlayerInputSource.Poll();

        Assert.Equal(IntVector2.Zero, playerInputState.MoveDirection); // nothing to flee, and the centre is where it is
        Assert.False(playerInputState.FireHeld);
    }

    [Fact]
    public void Constructor_WithAPlayerNumberBelowOne_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DemoPlayerInputSource(new Random(7), 0));
    }

    [Theory]
    [InlineData(1, -1)]
    [InlineData(2, 1)]
    public void Poll_WithTwoPlayersInTheMiddle_EachGoesToTheirOwnHalf(int playerNumber, int expectedMoveX)
    {
        var playField = EmptyTwoPlayerField();
        var centre = playField.PlayfieldWall.PlayfieldBounds.Center;
        foreach (var player in playField.Players)
            player.MoveTo(new IntVector2(centre.X, centre.Y));

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7), playerNumber);
        demoPlayerInputSource.Bind(playField);

        Assert.Equal(new IntVector2(expectedMoveX, 0), demoPlayerInputSource.Poll().MoveDirection);
    }

    [Fact]
    public void Poll_ForPlayerTwo_FleesTheRobotNearPlayerTwo()
    {
        var playField = EmptyTwoPlayerField();
        var centre = playField.PlayfieldWall.PlayfieldBounds.Center;
        var playerTwoPosition = new IntVector2(centre.X, centre.Y);
        playField.Players[1].MoveTo(playerTwoPosition);
        var robotOffsetFromPlayer = new IntVector2(0, -ScreenSize.ToPortPixelsFromArcadePixels(30));
        playField.MidWaveSpawners.EnforcerSpawner.Spawn(playerTwoPosition + robotOffsetFromPlayer);

        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7), 2);
        demoPlayerInputSource.Bind(playField);
        var playerInputState = demoPlayerInputSource.Poll();

        Assert.Equal(new IntVector2(0, 1), playerInputState.MoveDirection);
        Assert.Equal(new IntVector2(0, -1), playerInputState.ShootDirection);
    }

    [Fact]
    public void Poll_WithoutABoundField_IsIdle()
    {
        var demoPlayerInputSource = new DemoPlayerInputSource(new Random(7));

        var playerInputState = demoPlayerInputSource.Poll();

        Assert.Equal(IntVector2.Zero, playerInputState.MoveDirection);
        Assert.False(playerInputState.FireHeld);
    }

    private static PlayField EmptyField(Rectangle bounds)
    {
        return EmptyFieldWithInput(bounds, new FakeInputSource());
    }

    private static PlayField EmptyTwoPlayerField()
    {
        var secondPlayer = new PlayerStateParams(new FakeInputSource(), new LivesCounter(3), new ScoreBoard(0));
        return new PlayFieldBuilder().WithParameters(new WaveParams(1)).WithSecondPlayer(secondPlayer).WithBounds(FullBounds).Build();
    }

    private static PlayField EmptyFieldWithInput(Rectangle bounds, IPlayerInputSource playerInputSource)
    {
        var waveParams = new WaveParams(1);
        return new PlayFieldBuilder().WithParameters(waveParams).WithInput(playerInputSource).WithBounds(bounds).WithSeed(1234)
            .Build();
    }

    /// <summary>A stick the test can flip (PlayField's input reference is fixed at construction).</summary>
    private sealed class MutableStick : IPlayerInputSource
    {
        public PlayerInputState State { get; set; }

        public PlayerInputState Poll()
        {
            return State;
        }
    }
}
