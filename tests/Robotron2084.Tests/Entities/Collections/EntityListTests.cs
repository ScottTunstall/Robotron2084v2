using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Collections;
using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Enemies.Electrodes;
using Robotron2084.Events;
using Xunit;

namespace Robotron2084.Tests.Entities.Collections;

/// <summary>What every kind's list can count and answer, shown with electrodes, which take a while to die.</summary>
public sealed class EntityListTests
{
    [Fact]
    public void ADyingEntityIsStillOnTheField_ButNoLongerAlive()
    {
        var electrodes = CreateTwoElectrodes();

        electrodes[0].Kill(); // an electrode shrivels: dying, not yet dead

        Assert.Equal(2, electrodes.CountOnPlayfield());
        Assert.Equal(1, electrodes.CountAlive());
    }

    [Fact]
    public void AListIsAllDeadOnlyWhenNothingInItIsAliveOrDying()
    {
        var electrodes = CreateTwoElectrodes();
        Assert.False(electrodes.AreAllDead());

        electrodes[0].Kill();
        electrodes[1].Kill();

        Assert.False(electrodes.AreAllDead()); // still shrivelling
        Assert.True(new ElectrodeList().AreAllDead());
    }

    [Fact]
    public void AnyAliveIsTrueUntilTheLastOneStartsToDie()
    {
        var electrodes = CreateTwoElectrodes();
        Assert.True(electrodes.AnyAlive());

        electrodes[0].Kill();
        Assert.True(electrodes.AnyAlive());

        electrodes[1].Kill();
        Assert.False(electrodes.AnyAlive());
    }

    [Fact]
    public void FindFirstAlive_SkipsTheDying_AndGivesTheFirstLivingMatch()
    {
        var electrodes = CreateTwoElectrodes();

        Assert.Same(electrodes[0], electrodes.FindFirstAlive(_ => true));
        Assert.Same(electrodes[1], electrodes.FindFirstAlive(electrode => electrode.Position.X == 50));

        electrodes[0].Kill();

        Assert.Same(electrodes[1], electrodes.FindFirstAlive(_ => true));
        Assert.Null(electrodes.FindFirstAlive(electrode => electrode.Position.X == 10));
    }

    [Fact]
    public void GetFirstAliveTouching_GivesTheLivingEntityThatTouches_AndNullWhenItIsDying()
    {
        var electrodes = CreateTwoElectrodes();
        var toucher = CreateElectrodeAt(electrodes[1].Position);
        IEntityList<IEntity> entityList = electrodes;

        Assert.Same(electrodes[1], electrodes.GetFirstAliveTouching(toucher, new BoxContactTestStrategy()));
        Assert.Same(electrodes[1], entityList.GetFirstAliveTouching(toucher, new BoxContactTestStrategy()));

        electrodes[1].Kill();

        Assert.Null(electrodes.GetFirstAliveTouching(toucher, new BoxContactTestStrategy()));
    }

    [Fact]
    public void FindNearestAlive_MeasuresSidewaysPlusUpAndDown_AndSkipsTheDying()
    {
        var electrodes = CreateTwoElectrodes();
        IEntityList<IEntity> entityList = electrodes;

        Assert.Same(electrodes[0], electrodes.FindNearestAlive(new IntVector2(20, 10)));
        Assert.Same(electrodes[1], electrodes.FindNearestAlive(new IntVector2(45, 30)));
        Assert.Same(electrodes[1], entityList.FindNearestAlive(new IntVector2(45, 30)));

        electrodes[1].Kill();

        Assert.Same(electrodes[0], electrodes.FindNearestAlive(new IntVector2(45, 30)));
    }

    [Fact]
    public void FindNearestAlive_GivesATieToTheFirstInTheList_AndNullWhenNoneIsAlive()
    {
        var electrodes = CreateTwoElectrodes();

        Assert.Same(electrodes[0], electrodes.FindNearestAlive(new IntVector2(30, 10)));

        electrodes[0].Kill();
        electrodes[1].Kill();

        Assert.Null(electrodes.FindNearestAlive(new IntVector2(30, 10)));
        Assert.Null(new ElectrodeList().FindNearestAlive(new IntVector2(30, 10)));
    }

    [Fact]
    public void GetAlive_ListsOnlyTheLiving_InListOrder()
    {
        var electrodes = CreateThreeElectrodes();

        electrodes[1].Kill();

        Assert.Equal([electrodes[0], electrodes[2]], electrodes.GetAlive());
    }

    [Fact]
    public void GetAlive_WithATest_ListsOnlyTheLivingThatMatch()
    {
        var electrodes = CreateThreeElectrodes();

        electrodes[0].Kill();

        Assert.Equal([electrodes[1]], electrodes.GetAlive(electrode => electrode.Position.X < 90));
        Assert.Empty(electrodes.GetAlive(electrode => electrode.Position.X == 10));
    }

    [Fact]
    public void GetAliveTouching_ListsOnlyTheLivingThatTouch()
    {
        var electrodes = CreateThreeElectrodes();
        IEntityList<IEntity> entityList = electrodes;

        Assert.Equal([electrodes[1]], entityList.GetAliveTouching(CreateElectrodeAt(electrodes[1].Position), new BoxContactTestStrategy()));

        electrodes[1].Kill();

        Assert.Empty(entityList.GetAliveTouching(CreateElectrodeAt(electrodes[1].Position), new BoxContactTestStrategy()));
    }

    [Fact]
    public void GetEntitiesLastFirst_ListsFromTheLastAddedToTheFirst_WithoutChangingTheList()
    {
        var electrodes = CreateThreeElectrodes();

        Electrode[] inListOrder = [.. electrodes];

        Assert.Equal([electrodes[2], electrodes[1], electrodes[0]], electrodes.GetEntitiesLastFirst());
        Assert.Equal(inListOrder, electrodes);
    }

    private static Electrode CreateElectrodeAt(IntVector2 position)
    {
        return new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, position);
    }

    private static ElectrodeList CreateThreeElectrodes()
    {
        return
        [
            new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10)),
            new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(50, 10)),
            new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(90, 10))
        ];
    }

    private static ElectrodeList CreateTwoElectrodes()
    {
        return
        [
            new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(10, 10)),
            new Electrode(TestTextures.SharedTextureSet, NullGameEvents.Instance, new IntVector2(50, 10))
        ];
    }
}
