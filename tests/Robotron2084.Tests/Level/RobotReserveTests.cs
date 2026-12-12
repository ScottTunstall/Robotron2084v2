using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The robots a two-player simultaneous wave holds back for its doors (port only; notes §157).</summary>
public sealed class RobotReserveTests
{
    [Fact]
    public void AReserveOfNothing_IsEmpty()
    {
        Assert.True(new RobotReserve(null).IsEmpty());
        Assert.True(new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 0 }).IsEmpty());
        Assert.Equal(0, new RobotReserve(null).GetTotal());
        Assert.Empty(new RobotReserve(null).GetCounts());
    }

    [Fact]
    public void GetCounts_AndGetTotal_GiveWhatIsHeldBack_LeavingOutKindsWithNone()
    {
        var reserve = new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 4, [RobotKind.Brain] = 2, [RobotKind.Quark] = 0 });

        Assert.Equal(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 4, [RobotKind.Brain] = 2 }, reserve.GetCounts());
        Assert.Equal(6, reserve.GetTotal());
        Assert.False(reserve.IsEmpty());
    }

    [Fact]
    public void GetRandomBatch_GivesNoMoreThanAsked_NorMoreOfAKindThanIsHeld_AndTakesNothingOut()
    {
        var counts = new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 10, [RobotKind.Brain] = 2, [RobotKind.Spheroid] = 1 };
        for (var seed = 1; seed <= 20; seed++)
        {
            var reserve = new RobotReserve(counts);

            var batch = reserve.GetRandomBatch(8, new Random(seed));

            Assert.Equal(8, batch.Count);
            Assert.All(batch.GroupBy(kind => kind), group => Assert.InRange(group.Count(), 1, counts[group.Key]));
            Assert.Equal(13, reserve.GetTotal());
        }
    }

    [Fact]
    public void GetRandomBatch_GivesEverythingWhenLessIsHeldThanAsked()
    {
        var reserve = new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 2, [RobotKind.Tank] = 1 });

        var batch = reserve.GetRandomBatch(12, new Random(1));

        Assert.Equal([RobotKind.Grunt, RobotKind.Grunt, RobotKind.Tank], batch.Order());
    }

    [Fact]
    public void GetRandomBatch_MixesTheKinds()
    {
        var reserve = new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 20, [RobotKind.Brain] = 20 });
        var kindsSeen = new HashSet<RobotKind>();

        for (var seed = 1; seed <= 10; seed++)
            kindsSeen.UnionWith(reserve.GetRandomBatch(4, new Random(seed)));

        Assert.Equal(2, kindsSeen.Count);
    }

    [Fact]
    public void Remove_TakesTheRobotsOut_UntilNoneIsLeft()
    {
        var reserve = new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 2, [RobotKind.Brain] = 1 });

        reserve.Remove([RobotKind.Grunt, RobotKind.Brain]);
        Assert.Equal(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 1 }, reserve.GetCounts());

        reserve.Remove([RobotKind.Grunt]);
        Assert.True(reserve.IsEmpty());
    }

    [Fact]
    public void Remove_RefusesAKindItDoesNotHold()
    {
        var reserve = new RobotReserve(new Dictionary<RobotKind, int> { [RobotKind.Grunt] = 1 });

        Assert.Throws<InvalidOperationException>(() => reserve.Remove([RobotKind.Brain]));
    }
}
