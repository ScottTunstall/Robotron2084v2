using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Quarks;
using Robotron2084.Entities.Enemies.Spheroids;
using Robotron2084.Entities.Players;
using Robotron2084.Events;
using Robotron2084.Graphics;
using Robotron2084.Graphics.Models;
using Robotron2084.Session;
using Xunit;

namespace Robotron2084.Tests.Entities.Collisions;

/// <summary>
///     A laser touches the collision mask of a spheroid or a quark, the biggest frame of its spin, and a player touches the frame
///     it is showing (ROM: <c>$D7F0</c> to <c>$D7FA</c>, with the masks set at <c>$11A1</c> and <c>$4B71</c>).
/// </summary>
public sealed class CollisionMaskTests
{
    private static readonly PixelContactTestStrategy PixelContactTestStrategy = new(new MaskOnlyPixelCollision());
    private static readonly IntVector2 Spot = new(200, 200);

    private static readonly EntityParams PixelTestedEntityParams =
        new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new Random(1), PixelContactTestStrategy);

    private readonly IEntity[] _entitiesWithMasks =
    [
        new Spheroid(PixelTestedEntityParams, Spot, 10, 10),
        new Quark(PixelTestedEntityParams, Spot, new QuarkWaveParams(10, 60))
    ];

    [Fact]
    public void ALaserTouchesTheCollisionMask_WhereTheFrameShowingIsMissed()
    {
        var laser = new PlayerLaser(PixelTestedEntityParams, Spot, Direction8.Up);

        Assert.All(_entitiesWithMasks, entity => Assert.True(PixelContactTestStrategy.Touches(laser, entity)));
    }

    [Fact]
    public void APlayerTouchesTheFrameShowing_NotTheCollisionMask()
    {
        var player = new Player(PixelTestedEntityParams, Spot, new LivesCounter(3));

        Assert.All(_entitiesWithMasks, entity => Assert.False(PixelContactTestStrategy.Touches(player, entity)));
    }

    [Fact]
    public void AGruntHasNoCollisionMask()
    {
        Assert.False(PixelContactTestStrategy.Touches(new PlayerLaser(PixelTestedEntityParams, Spot, Direction8.Up),
            new Grunt(PixelTestedEntityParams, Spot, 15)));
    }

    [Fact]
    public void TheCollisionMaskIsTheFifthFrame()
    {
        // ROM: $1502, where the spheroid's frames start at $14F2, and $50D2, where the quark's start at $50C2. Each takes 4 bytes.
        Assert.Equal((0x1502 - 0x14F2) / 4, Spheroid.CollisionMaskAnimationFrame);
        Assert.Equal((0x50D2 - 0x50C2) / 4, Quark.CollisionMaskAnimationFrame);
    }

    /// <summary>Gives everything a full sprite, apart from a thing with a collision mask: the frame it is showing is empty.</summary>
    private sealed class MaskOnlyPixelCollision : IPixelCollision
    {
        private static readonly SpriteMask EmptySpriteMask = SpriteMask.CreateFromPixels(1, 1, []);
        private static readonly SpriteMask FullSpriteMask = SpriteMask.CreateFromPixels(1, 1, [(0, 0)]);
        private static readonly Rectangle SharedBounds = new(0, 0, 1, 1);

        public SpriteShape? GetShape(IEntity entity)
        {
            return new SpriteShape(entity is PlayerLaser or Player ? FullSpriteMask : EmptySpriteMask, SharedBounds);
        }

        public SpriteShape? GetCollisionMaskShape(IEntity entity)
        {
            return entity is ICollisionMaskSource ? new SpriteShape(FullSpriteMask, SharedBounds) : GetShape(entity);
        }

        public bool Overlaps(SpriteShape a, SpriteShape b)
        {
            return SpriteMask.Overlaps(a.SpriteMask, a.DrawnBounds, b.SpriteMask, b.DrawnBounds);
        }
    }
}
