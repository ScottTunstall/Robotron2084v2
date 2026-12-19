using Robotron2084.Core.Models;
using Robotron2084.Entities.Collisions;

namespace Robotron2084.Entities.Collections;

/// <summary>
///     A list of entities that can be gone through in order, asked about the ones that are alive, and cleared of the dead,
///     whatever kind of entity it holds.
/// </summary>
/// <remarks>
///     A list of one kind can be used as a list of any entity (an <c>IEntityList&lt;Grunt&gt;</c> is an
///     <c>IEntityList&lt;IEntity&gt;</c>), so lists of different kinds can be held and walked together.
/// </remarks>
/// <typeparam name="T">The kind of entity the list holds.</typeparam>
public interface IEntityList<out T> : IReadOnlyList<T>
    where T : class, IEntity
{
    /// <summary>Takes the dead entities out of the list.</summary>
    void PruneDead();

    /// <summary>Says whether every entity in the list is dead. An empty list counts as all dead.</summary>
    /// <returns>True when none is alive or still dying.</returns>
    bool AreAllDead();

    /// <summary>Counts the entities in the list that are still alive.</summary>
    /// <returns>How many are alive. One that has begun to die is not counted.</returns>
    int CountAlive();

    /// <summary>Finds the living entity nearest a point, measuring sideways plus up and down. The first in the list wins a tie.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The entity, or null when none is alive.</returns>
    T? FindNearestAlive(IntVector2 from);

    /// <summary>Finds the first entity that is alive and touches another one.</summary>
    /// <param name="toucher">The entity doing the touching, such as a laser or a player.</param>
    /// <param name="contactTestStrategy">How to tell whether two entities touch.</param>
    /// <returns>The entity, or null when no living one touches <paramref name="toucher" />.</returns>
    T? GetFirstAliveTouching(IEntity toucher, IContactTestStrategy contactTestStrategy);

    /// <summary>Lists the entities that are alive and touch another one, in list order.</summary>
    /// <param name="toucher">The entity doing the touching, such as a player.</param>
    /// <param name="contactTestStrategy">How to tell whether two entities touch.</param>
    IReadOnlyList<T> GetAliveTouching(IEntity toucher, IContactTestStrategy contactTestStrategy);

    /// <summary>Lists the entities from the last one added to the first.</summary>
    IEnumerable<IEntity> GetEntitiesLastFirst();
}
