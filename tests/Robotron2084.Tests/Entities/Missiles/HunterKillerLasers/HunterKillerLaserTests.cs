using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.Missiles.HunterKillerLasers;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Missiles.HunterKillerLasers;

/// <summary>How a hunter killer's laser flies (port only; notes §175).</summary>
public sealed class HunterKillerLaserTests
{
    private static readonly GameTime OneTick = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    [Theory]
    [InlineData(100, 0)]
    [InlineData(-30, 70)]
    [InlineData(17, -200)]
    [InlineData(-300, -41)]
    [InlineData(0, 0)]
    public void ItFliesStraightAtItsAim_AsFastAtEveryAngle(int gapX, int gapY)
    {
        var velocity = HunterKillerLaser.GetVelocitySubpixels(new IntVector2(gapX, gapY));

        var speed = Math.Sqrt((velocity.X * (double)velocity.X) + (velocity.Y * (double)velocity.Y));
        Assert.Equal(HunterKillerTuning.LaserSpeedPixels * ScreenSize.SubpixelsPerPixel, speed, 1.0);
        if (gapX != 0 || gapY != 0)
            Assert.Equal(Math.Atan2(gapY, gapX), Math.Atan2(velocity.Y, velocity.X), 0.01);
    }

    [Fact]
    public void ItKillsThePlayerItReaches()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(8)).WithPlayerInvincible(false).WithSeed(1).Build();
        playField.SkipWaveStart();
        var playerCentre = playField.Player.GetBounds().Center;
        var aim = new IntVector2(playerCentre.X, playerCentre.Y);
        playField.PlayfieldEntities.HunterKillerLasers.Add(new HunterKillerLaser(playField.EntityParams, aim + new IntVector2(130, -70), aim));

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
            playField.Update(OneTick);

        Assert.False(playField.Player.IsAlive());
    }

    [Fact]
    public void ItIsGoneWhenItReachesAWall()
    {
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(8)).WithSeed(1).Build();
        playField.SkipWaveStart();
        var bounds = playField.GetPlayfieldBounds();
        var laser = new HunterKillerLaser(playField.EntityParams, new IntVector2(bounds.Right - 60, bounds.Y + 60), new IntVector2(bounds.Right, bounds.Y + 40));
        playField.PlayfieldEntities.HunterKillerLasers.Add(laser);

        for (var tick = 0; tick < ArcadeClock.PortTicksPerSecond; tick++)
            playField.Update(OneTick);

        Assert.True(laser.IsDead());
        Assert.Empty(playField.PlayfieldEntities.HunterKillerLasers);
    }
}
