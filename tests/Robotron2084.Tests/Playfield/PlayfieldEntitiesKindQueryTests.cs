using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.BerzerkRobots;
using Robotron2084.Entities.Enemies.Grunts;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Playfield;
using Xunit;

namespace Robotron2084.Tests.Playfield;

/// <summary>The questions the field's lists answer about one kind of enemy, picked by its <see cref="EnemyKind" />.</summary>
public sealed class PlayfieldEntitiesKindQueryTests
{
    [Fact]
    public void GetFirstAliveTouching_LooksOnlyInTheListOfTheKindGiven_AndSkipsTheDead()
    {
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(100, 100));
        playfieldEntities.Grunts.Add(firstGrunt);
        playfieldEntities.Grunts.Add(secondGrunt);
        var toucher = CreateGrunt(new IntVector2(100, 100));

        Assert.Same(firstGrunt, playfieldEntities.GetFirstAliveTouching(EnemyKind.Grunt, toucher, new BoxContactTestStrategy()));
        Assert.Null(playfieldEntities.GetFirstAliveTouching(EnemyKind.Hulk, toucher, new BoxContactTestStrategy()));

        firstGrunt.Kill();

        Assert.Same(secondGrunt, playfieldEntities.GetFirstAliveTouching(EnemyKind.Grunt, toucher, new BoxContactTestStrategy()));
    }

    [Fact]
    public void GetAliveTouching_ListsTheLivingOfTheKindGivenThatTouch()
    {
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var deadGrunt = CreateGrunt(new IntVector2(300, 100));
        var touchingGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(deadGrunt);
        playfieldEntities.Grunts.Add(touchingGrunt);
        playfieldEntities.Grunts.Add(CreateGrunt(new IntVector2(500, 100)));
        var toucher = CreateGrunt(new IntVector2(300, 100));

        deadGrunt.Kill();

        Assert.Equal([touchingGrunt], playfieldEntities.GetAliveTouching(EnemyKind.Grunt, toucher, new BoxContactTestStrategy()));
        Assert.Empty(playfieldEntities.GetAliveTouching(EnemyKind.Hulk, toucher, new BoxContactTestStrategy()));
    }

    [Fact]
    public void GetEntitiesLastFirst_ListsTheKindGivenFromTheLastAddedToTheFirst()
    {
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var firstGrunt = CreateGrunt(new IntVector2(100, 100));
        var secondGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(firstGrunt);
        playfieldEntities.Grunts.Add(secondGrunt);

        Assert.Equal([secondGrunt, firstGrunt], playfieldEntities.GetEntitiesLastFirst(EnemyKind.Grunt));
    }

    [Fact]
    public void CountAliveEnemiesWhoMustDie_CountsTheLivingEnemiesWhoMustDie_ButNotHulks()
    {
        var playfieldEntities = new PlayfieldEntities(new NoEntityUpdateAndDraw());
        var deadGrunt = CreateGrunt(new IntVector2(300, 100));
        playfieldEntities.Grunts.Add(CreateGrunt(new IntVector2(100, 100)));
        playfieldEntities.Grunts.Add(deadGrunt);
        playfieldEntities.BerzerkRobots.Add(new BerzerkRobot(TestEntityParams.Create(new Random(2)), new IntVector2(100, 200)));
        playfieldEntities.Hulks.Add(new Hulk(TestEntityParams.Create(new Random(3)), new IntVector2(200, 200), 8, () => IntVector2.Zero));
        deadGrunt.Kill();

        Assert.Equal(2, playfieldEntities.CountAliveEnemiesWhoMustDie());
    }

    private static Grunt CreateGrunt(IntVector2 position)
    {
        return new Grunt(TestEntityParams.Create(new Random(1)), position, 15);
    }
}
