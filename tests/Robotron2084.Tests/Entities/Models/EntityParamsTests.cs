using Robotron2084.Entities.Collisions;
using Robotron2084.Entities.Models;
using Robotron2084.Events;
using Xunit;

namespace Robotron2084.Tests.Entities.Models;

/// <summary>What every entity is built with.</summary>
public sealed class EntityParamsTests
{
    [Fact]
    public void KeepsWhatItIsGiven()
    {
        var random = new Random(1);
        var contactTestStrategy = new BoxContactTestStrategy();

        var entityParams = new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, random, contactTestStrategy);

        Assert.Same(TestTextures.SharedTextureSet, entityParams.TextureSet);
        Assert.Same(NullGameEvents.Instance, entityParams.GameEvents);
        Assert.Same(random, entityParams.Random);
        Assert.Same(contactTestStrategy, entityParams.ContactTestStrategy);
    }

    [Fact]
    public void RefusesANullContactTestStrategy()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, new Random(1), null!));
    }

    [Fact]
    public void RefusesANullPlaceToAnnounceTo()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, null!, new Random(1), new BoxContactTestStrategy()));
    }

    [Fact]
    public void RefusesANullRandomSource()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(TestTextures.SharedTextureSet, NullGameEvents.Instance, null!, new BoxContactTestStrategy()));
    }

    [Fact]
    public void RefusesANullTextureSet()
    {
        _ = Assert.Throws<ArgumentNullException>(() => new EntityParams(null!, NullGameEvents.Instance, new Random(1), new BoxContactTestStrategy()));
    }
}
