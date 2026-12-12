using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Events;
using Robotron2084.Level;
using Robotron2084.Level.Collisions;
using Robotron2084.Level.Models;
using Robotron2084.Tests.Entities.Extensions;
using Xunit;

namespace Robotron2084.Tests.Entities;

public sealed class LaserSlotsTests
{
    [Fact]
    public void Fire_AfterDeactivation_ReusesTheFreedSlot()
    {
        LaserSlots laserSlots = new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new BoxContactTest());

        for (var i = 0; i < LaserSlots.Capacity; i++)
            laserSlots.Fire(new IntVector2(100 + i * 20, 100), Direction8.Up);

        laserSlots.Slots[0]!.Kill();

        var laser = laserSlots.FireAndGet(new IntVector2(300, 300), Direction8.Right);
        Assert.NotNull(laser);
        Assert.Equal(Direction8.Right, laser!.Direction);
        Assert.Equal(3, laserSlots.GetActiveLasers().Count());
    }

    [Fact]
    public void Fire_AllowsThreeLiveLasersThenHasNoFreeSlot()
    {
        LaserSlots laserSlots = new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new BoxContactTest());

        laserSlots.Fire(new IntVector2(100, 100), Direction8.Up);
        laserSlots.Fire(new IntVector2(120, 100), Direction8.Up);
        laserSlots.Fire(new IntVector2(140, 100), Direction8.Up);
        Assert.False(laserSlots.HasFreeSlot());
        Assert.Equal(3, laserSlots.GetActiveLasers().Count());
    }

    [Fact]
    public void GetHits_GivesTheFirstLivingRobotOfTheKindAskedFor_ForEachLaser()
    {
        LaserSlots laserSlots = new(TestTextures.SharedTextureSet, NullGameEvents.Instance, new BoxContactTest());
        IntVector2 spot = new(200, 200);
        var laser = laserSlots.FireAndGet(spot, Direction8.Up);
        var fieldEntities = new FieldEntities();
        var grunt = new Grunt(TestEntityParams.Create(new Random(1)), spot, 15);
        fieldEntities.Grunts.Add(grunt);

        var hit = Assert.Single(laserSlots.GetHits(RobotKinds.GetInfo(RobotKind.Grunt), fieldEntities));
        Assert.Same(laser, hit.PlayerLaser);
        Assert.Same(grunt, hit.TargetEntity);

        Assert.Empty(laserSlots.GetHits(RobotKinds.GetInfo(RobotKind.Hulk), fieldEntities));
    }
}
