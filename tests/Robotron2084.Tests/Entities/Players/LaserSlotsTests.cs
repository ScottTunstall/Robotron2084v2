using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Players;
using Robotron2084.Playfield;
using Robotron2084.Tests.Entities.Extensions;
using Xunit;

namespace Robotron2084.Tests.Entities.Players;

public sealed class LaserSlotsTests
{
    [Fact]
    public void Fire_AfterDeactivation_ReusesTheFreedSlot()
    {
        LaserSlots laserSlots = new(TestEntityParams.Create(new Random(1)));

        for (var i = 0; i < LaserSlots.Capacity; i++)
            laserSlots.Fire(new IntVector2(100 + i * 20, 100), Direction8.Up);

        laserSlots.First().Kill();
        Assert.Equal(LaserSlots.Capacity - 1, laserSlots.Count());

        var laser = laserSlots.FireAndGet(new IntVector2(300, 300), Direction8.Right);
        Assert.NotNull(laser);
        Assert.Equal(Direction8.Right, laser!.Direction);
        Assert.Equal(LaserSlots.Capacity, laserSlots.Count());
    }

    /// <summary>ROM <c>$31E3</c>, <c>CMPB #$04 / BCC</c>: no new laser when 4 are in flight.</summary>
    [Fact]
    public void Fire_AllowsFourLiveLasersThenHasNoFreeSlot()
    {
        LaserSlots laserSlots = new(TestEntityParams.Create(new Random(1)));

        laserSlots.Fire(new IntVector2(100, 100), Direction8.Up);
        laserSlots.Fire(new IntVector2(120, 100), Direction8.Up);
        laserSlots.Fire(new IntVector2(140, 100), Direction8.Up);
        Assert.True(laserSlots.HasFreeSlot());
        laserSlots.Fire(new IntVector2(160, 100), Direction8.Up);
        Assert.False(laserSlots.HasFreeSlot());
        Assert.Equal(4, laserSlots.Count());
    }

    [Fact]
    public void GetHits_GivesTheFirstLivingRobotOfTheKindAskedFor_ForEachLaser()
    {
        LaserSlots laserSlots = new(TestEntityParams.Create(new Random(1)));
        IntVector2 spot = new(200, 200);
        var laser = laserSlots.FireAndGet(spot, Direction8.Up);
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), spot, 15);
        playfieldEntities.Grunts.Add(grunt);

        var hit = Assert.Single(laserSlots.GetHits(EnemyKinds.GetInfo(EnemyKind.Grunt), playfieldEntities));
        Assert.Same(laser, hit.PlayerLaser);
        Assert.Same(grunt, hit.TargetEntity);

        Assert.Empty(laserSlots.GetHits(EnemyKinds.GetInfo(EnemyKind.Hulk), playfieldEntities));
    }
}
