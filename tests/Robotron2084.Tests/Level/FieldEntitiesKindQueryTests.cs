using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>The questions the field's lists answer about one kind of robot, picked by its <see cref="RobotKind" />.</summary>
public sealed class FieldEntitiesKindQueryTests
{
    [Fact]
    public void FindFirstAlive_LooksOnlyInTheListOfTheKindGiven_AndSkipsTheDead()
    {
        var fieldEntities = new FieldEntities();
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(300, 100));
        fieldEntities.Grunts.Add(firstGrunt);
        fieldEntities.Grunts.Add(secondGrunt);

        Assert.Same(firstGrunt, fieldEntities.FindFirstAlive(RobotKind.Grunt, _ => true));
        Assert.Null(fieldEntities.FindFirstAlive(RobotKind.Hulk, _ => true));

        firstGrunt.Kill();

        Assert.Same(secondGrunt, fieldEntities.FindFirstAlive(RobotKind.Grunt, _ => true));
    }

    [Fact]
    public void GetAlive_ListsTheLivingOfTheKindGivenThatMatch()
    {
        var fieldEntities = new FieldEntities();
        var leftGrunt = CreateGrunt(new IntVector2(100, 100));
        var middleGrunt = CreateGrunt(new IntVector2(300, 100));
        var rightGrunt = CreateGrunt(new IntVector2(500, 100));
        fieldEntities.Grunts.Add(leftGrunt);
        fieldEntities.Grunts.Add(middleGrunt);
        fieldEntities.Grunts.Add(rightGrunt);

        leftGrunt.Kill();

        Assert.Equal([middleGrunt], fieldEntities.GetAlive(RobotKind.Grunt, entity => entity.Position.X < 400));
        Assert.Empty(fieldEntities.GetAlive(RobotKind.Hulk, _ => true));
    }

    [Fact]
    public void GetEntitiesLastFirst_ListsTheKindGivenFromTheLastAddedToTheFirst()
    {
        var fieldEntities = new FieldEntities();
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(300, 100));
        fieldEntities.Grunts.Add(firstGrunt);
        fieldEntities.Grunts.Add(secondGrunt);

        Assert.Equal([secondGrunt, firstGrunt], fieldEntities.GetEntitiesLastFirst(RobotKind.Grunt));
    }

    private static Grunt CreateGrunt(IntVector2 position)
    {
        return new Grunt(TestEntityParams.Create(new Random(1)), position, 15);
    }
}
