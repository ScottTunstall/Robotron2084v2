using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The questions the field's lists answer about one kind of robot, picked by its <see cref="RobotKind" />.</summary>
public sealed class PlayfieldEntitiesKindQueryTests
{
    [Fact]
    public void FindFirstAlive_LooksOnlyInTheListOfTheKindGiven_AndSkipsTheDead()
    {
        var playfieldEntities = new PlayfieldEntities();
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(firstGrunt);
        playfieldEntities.Grunts.Add(secondGrunt);

        Assert.Same(firstGrunt, playfieldEntities.FindFirstAlive(RobotKind.Grunt, _ => true));
        Assert.Null(playfieldEntities.FindFirstAlive(RobotKind.Hulk, _ => true));

        firstGrunt.Kill();

        Assert.Same(secondGrunt, playfieldEntities.FindFirstAlive(RobotKind.Grunt, _ => true));
    }

    [Fact]
    public void GetAlive_ListsTheLivingOfTheKindGivenThatMatch()
    {
        var playfieldEntities = new PlayfieldEntities();
        var leftGrunt = CreateGrunt(new IntVector2(100, 100));
        var middleGrunt = CreateGrunt(new IntVector2(300, 100));
        var rightGrunt = CreateGrunt(new IntVector2(500, 100));
        playfieldEntities.Grunts.Add(leftGrunt);
        playfieldEntities.Grunts.Add(middleGrunt);
        playfieldEntities.Grunts.Add(rightGrunt);

        leftGrunt.Kill();

        Assert.Equal([middleGrunt], playfieldEntities.GetAlive(RobotKind.Grunt, entity => entity.Position.X < 400));
        Assert.Empty(playfieldEntities.GetAlive(RobotKind.Hulk, _ => true));
    }

    [Fact]
    public void GetEntitiesLastFirst_ListsTheKindGivenFromTheLastAddedToTheFirst()
    {
        var playfieldEntities = new PlayfieldEntities();
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(firstGrunt);
        playfieldEntities.Grunts.Add(secondGrunt);

        Assert.Equal([secondGrunt, firstGrunt], playfieldEntities.GetEntitiesLastFirst(RobotKind.Grunt));
    }

    [Fact]
    public void CountEnemiesAlive_CountsTheLivingEnemiesThatMustBeCleared_ButNotHulks()
    {
        var playfieldEntities = new PlayfieldEntities();
        var deadGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(CreateGrunt(new IntVector2(100, 100)));
        playfieldEntities.Grunts.Add(deadGrunt);
        playfieldEntities.BerzerkRobots.Add(new BerzerkRobot(TestEntityParams.Create(new Random(2)), new IntVector2(100, 200)));
        playfieldEntities.Hulks.Add(new Hulk(TestEntityParams.Create(new Random(3)), new IntVector2(200, 200), 8, () => IntVector2.Zero));
        deadGrunt.Kill();

        Assert.Equal(2, playfieldEntities.CountEnemiesAlive());
    }

    private static Grunt CreateGrunt(IntVector2 position)
    {
        return new Grunt(TestEntityParams.Create(new Random(1)), position, 15);
    }
}
