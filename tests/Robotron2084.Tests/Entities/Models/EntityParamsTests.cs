using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Models;
using Robotron2084.Events;
using Robotron2084.Level.Collisions;
using Xunit;

namespace Robotron2084.Tests.Entities.Models;

/// <summary>What every entity is built with.</summary>
public sealed class EntityParamsTests
{
    [Fact]
    public void KeepsWhatItIsGiven()
    {
        var random = new Random(1);
        var contactTest = new BoxContactTest();

        var entityParams = new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, random, contactTest);

        Assert.Same(TestTextures.SharedTextureSet, entityParams.TextureSet);
        Assert.Same(NullGameEvents.Instance, entityParams.GameEvents);
        Assert.Same(random, entityParams.Random);
        Assert.Same(contactTest, entityParams.ContactTest);
    }

    [Fact]
    public void RefusesANullContactTest()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, new Random(1), null!));
    }

    [Fact]
    public void RefusesANullPlaceToAnnounceTo()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, null!, new Random(1), new BoxContactTest()));
    }

    [Fact]
    public void RefusesANullRandomSource()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, null!, new BoxContactTest()));
    }

    [Fact]
    public void RefusesANullTextureSet()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(null!, NullGameEvents.Instance, new Random(1), new BoxContactTest()));
    }
}
