namespace Robotron2084.Entities.Collisions;

/// <summary>Two things are touching when the boxes around them overlap. Used when there are no sprites to compare.</summary>
public sealed class BoxContactTestStrategy : IContactTestStrategy
{
    /// <inheritdoc />
    public bool Touches(IEntity firstEntity, IEntity secondEntity)
    {
        return firstEntity.GetBounds().Intersects(secondEntity.GetBounds());
    }
}
