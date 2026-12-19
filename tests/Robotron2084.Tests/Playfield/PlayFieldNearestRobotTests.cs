using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>
///     (notes §94) The nearest-living-robot accessor the attract demo's
///     phony player steers by. Manhattan distance, same rule as the ROM's GETHTG
///     (notes §90/§94.3); every kind the demo player chases counts; the dead are ignored.
/// </summary>
public sealed class PlayFieldNearestRobotTests
{
    private static readonly Rectangle Bounds =
        new(ScreenSize.ToPortPixelsFromArcadePixels(20), ScreenSize.ToPortPixelsFromArcadePixels(20),
            ScreenSize.Width - ScreenSize.ToPortPixelsFromArcadePixels(40),
            ScreenSize.Height - ScreenSize.ToPortPixelsFromArcadePixels(40));

    [Fact]
    public void NearestLivingRobotPositionTo_IgnoresDeadRobots()
    {
        var playField = EmptyField();
        var player = playField.Player.Position;
        var far = player + new IntVector2(0, 300);
        var near = player + new IntVector2(0, 100);

        playField.MidWaveSpawners.EnforcerSpawner.Spawn(far);
        var tank = playField.MidWaveSpawners.TankSpawner.Spawn(near);
        tank.Kill();

        Assert.Equal(far, playField.PlayfieldEntities.GetNearestLivingRobotPosition(player));
    }

    [Fact]
    public void NearestLivingRobotPositionTo_ReturnsTheCloserOfTwo()
    {
        var playField = EmptyField();
        var player = playField.Player.Position;
        var far = player + new IntVector2(0, 300);
        var near = player + new IntVector2(0, 100);

        playField.MidWaveSpawners.EnforcerSpawner.Spawn(far);
        var nearTank = playField.MidWaveSpawners.TankSpawner.Spawn(near);

        Assert.Equal(nearTank.Position, playField.PlayfieldEntities.GetNearestLivingRobotPosition(player));
    }

    [Fact]
    public void NearestLivingRobotPositionTo_WithNoRobots_IsNull()
    {
        var playField = EmptyField();

        Assert.Null(playField.PlayfieldEntities.GetNearestLivingRobotPosition(playField.Player.Position));
    }

    private static PlayField EmptyField()
    {
        var waveParams = new WaveParams(1);
        return new PlayFieldBuilder().WithParameters(waveParams).WithBounds(Bounds).WithSeed(42).Build();
    }
}
