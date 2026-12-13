using System.Collections;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level;

namespace Robotron2084.Entities.Collections;

/// <summary>
///     Holds every enemy or object of one kind that is on the field, and does the jobs they all share: updating them,
///     clearing out the dead ones, drawing them and counting them. Each kind has its own list type built on this one,
///     which holds the questions that are only about that kind.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: no single matching routine. This list belongs to the C# version. It copies
///             the original game's habit of keeping a separate list for each kind of object, where each object
///             holds a pointer to the next one (see <c>RRDX2.ASM</c>'s <c>NEXT</c>/<c>NEXTZ</c> field)
///         </item>
///         <item>
///             Disassembly: no single matching routine, though it describes the same
///             habit (for example <c>spheroids_enforcers_quarks_sparks_shells</c> ($9817),
///             <c>family_list_pointer</c> and <c>electrode_list_pointer</c>, each described as a "linked list
///             of..." its own kind of object).
///         </item>
///     </list>
/// </remarks>
/// <typeparam name="T">The kind of entity the list holds.</typeparam>
public abstract class EntityList<T> : IEntityList, IReadOnlyList<T>
    where T : class, IEntity
{
    private readonly List<T> _items = [];

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <summary>Every entity in the list, whatever kind it is.</summary>
    public IEnumerable<IEntity> PlayfieldEntities => _items;

    /// <summary>The entity at <paramref name="index" />.</summary>
    /// <param name="index">Its place in the list, counting from 0.</param>
    public T this[int index] => _items[index];

    /// <summary>Adds an entity to the list.</summary>
    /// <param name="entity">The entity to add.</param>
    /// <exception cref="ArgumentNullException">The entity is null.</exception>
    public virtual void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        _items.Add(entity);
    }

    /// <summary>Says whether any entity in the list is still alive.</summary>
    /// <returns>True when at least one is alive.</returns>
    public bool AnyAlive()
    {
        return _items.Any(entity => entity.IsAlive());
    }

    /// <inheritdoc />
    public bool AreAllDead()
    {
        return _items.All(entity => entity.IsDead());
    }

    /// <summary>Counts the entities in the list that are still alive.</summary>
    /// <returns>How many are alive. One that has begun to die is not counted.</returns>
    public int CountAlive()
    {
        return _items.Count(entity => entity.IsAlive());
    }

    /// <summary>Counts the entities still on the field: alive, or still playing their death.</summary>
    /// <returns>How many are not yet dead.</returns>
    public int CountOnPlayfield()
    {
        return _items.Count(entity => !entity.IsDead());
    }

    /// <inheritdoc />
    public void DrawAll(SpriteBatch spriteBatch, PlayField playField)
    {
        foreach (var entity in _items)
            playField.DrawEntity(entity, spriteBatch);
    }

    /// <summary>Finds the first entity that is alive and matches a test.</summary>
    /// <param name="isMatch">The test, such as touching a player.</param>
    /// <returns>The entity, or null when none that is alive matches.</returns>
    public T? FindFirstAlive(Func<T, bool> isMatch)
    {
        return _items.FirstOrDefault(entity => entity.IsAlive() && isMatch(entity));
    }

    /// <summary>Finds the living entity nearest a point, measuring sideways plus up and down. The first in the list wins a tie.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The entity, or null when none is alive.</returns>
    public T? FindNearestAlive(IntVector2 from)
    {
        return _items.Where(entity => entity.IsAlive()).MinBy(entity => entity.Position.GetManhattanDistance(from));
    }

    /// <summary>Says whether a living entity touches a box.</summary>
    /// <param name="bounds">The box to test, in port pixels.</param>
    public bool HasAliveTouching(Rectangle bounds)
    {
        return _items.Any(entity => entity.IsAlive() && entity.GetBounds().Intersects(bounds));
    }

    /// <summary>Lists the entities that are alive, in list order.</summary>
    public IReadOnlyList<T> GetAlive()
    {
        return [.. _items.Where(entity => entity.IsAlive())];
    }

    /// <summary>Lists the entities that are alive and match a test, in list order.</summary>
    /// <param name="isMatch">The test, such as touching a player.</param>
    public IReadOnlyList<T> GetAlive(Func<T, bool> isMatch)
    {
        return [.. _items.Where(entity => entity.IsAlive() && isMatch(entity))];
    }

    /// <inheritdoc />
    public IEnumerable<IEntity> GetEntitiesLastFirst()
    {
        return Enumerable.Reverse(_items);
    }

    /// <summary>Goes through the list in order.</summary>
    public IEnumerator<T> GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEntity? IEntityList.FindFirstAlive(Func<IEntity, bool> isMatch)
    {
        return FindFirstAlive(isMatch);
    }

    IReadOnlyList<IEntity> IEntityList.GetAlive(Func<IEntity, bool> isMatch)
    {
        return GetAlive(isMatch);
    }

    IEntity? IEntityList.FindNearestAlive(IntVector2 from)
    {
        return FindNearestAlive(from);
    }

    /// <inheritdoc />
    public void PruneDead()
    {
        _items.RemoveAll(entity => entity.IsDead());
    }

    /// <inheritdoc />
    public void UpdateAll(GameTime gameTime, PlayField playField)
    {
        foreach (var entity in _items)
            playField.UpdateEntity(entity, gameTime);
    }
}
