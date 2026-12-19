using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemy.BerzerkRobots;
using Robotron2084.Entities.Enemy.Electrodes;
using Robotron2084.Events;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemy.BerzerkRobots;

/// <summary>The author's Berzerk robots, which meet an electrode as a grunt does.</summary>
public sealed class BerzerkRobotListTests
{
    [Fact]
    public void GetElectrodeHits_GivesEachLivingRobotOnAStandingElectrode()
    {
        var robotOnElectrode = CreateBerzerkRobot(new IntVector2(100, 100));
        var robotAway = CreateBerzerkRobot(new IntVector2(400, 100));
        var deadRobotOnElectrode = CreateBerzerkRobot(new IntVector2(100, 100));
        deadRobotOnElectrode.Kill();
        var electrode = new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(100, 100));
        BerzerkRobotList berzerkRobots = [robotOnElectrode, robotAway, deadRobotOnElectrode];

        var hit = Assert.Single(berzerkRobots.GetElectrodeHits([electrode]));

        Assert.Same(robotOnElectrode, hit.BerzerkRobot);
        Assert.Same(electrode, hit.Electrode);
    }

    private static BerzerkRobot CreateBerzerkRobot(IntVector2 position)
    {
        return new BerzerkRobot(TestEntityParams.Create(new Random(1)), position);
    }
}
