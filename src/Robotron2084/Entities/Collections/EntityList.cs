using System.Collections;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Level;
using Robotron2084.Level.Collisions;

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
///     <para>
///         The questions asked on every tick are plain loops, not LINQ. A LINQ call makes a new iterator each time, and a
///         new delegate whenever its lambda uses a variable from outside it, so at 60 ticks a second it leaves a steady
///         stream of garbage for the collector. LINQ stays where it makes nothing: a lambda that uses nothing from outside
///         itself, run over the list.
///     </para>
/// </remarks>
/// <typeparam name="T">The kind of entity the list holds.</typeparam>
public abstract class EntityList<T> : IEntityList<T>, IReadOnlyList<T>
    where T : class, IEntity
{
    private readonly List<T> _items = [];

    /// <inheritdoc />
    public int Count => _items.Count;

    /// <summary>The entity at <paramref name="index" />.</summary>
    /// <param name="index">Its place in the list, counting from 0.</param>
    public T this[int index] => _items[index];

    /// <summary>Every entity in the list, whatever kind it is.</summary>
    public IEnumerable<IEntity> PlayfieldEntities => _items;

    /// <inheritdoc />
    public void UpdateAll(GameTime gameTime, PlayField playField)
    {
        foreach (var entity in _items)
            playField.UpdateEntity(entity, gameTime);
    }

    /// <inheritdoc />
    public void DrawAll(SpriteBatch spriteBatch, PlayField playField)
    {
        foreach (var entity in _items)
            playField.DrawEntity(entity, spriteBatch);
    }

    /// <summary>Adds an entity to the list.</summary>
    /// <param name="entity">The entity to add.</param>
    /// <exception cref="ArgumentNullException">The entity is null.</exception>
    public virtual void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        _items.Add(entity);
    }

    /// <inheritdoc />
    public void PruneDead()
    {
        _items.RemoveAll(entity => entity.IsDead());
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

    /// <summary>Finds the first entity that is alive and matches a test.</summary>
    /// <param name="isMatch">The test, such as touching a player.</param>
    /// <returns>The entity, or null when none that is alive matches.</returns>
    public T? FindFirstAlive(Func<T, bool> isMatch)
    {
        // A loop, not LINQ: LINQ would wrap isMatch in a second lambda, made afresh on every call.
        foreach (var entity in _items)
            if (entity.IsAlive() && isMatch(entity))
                return entity;

        return null;
    }

    /// <summary>Finds the living entity nearest a point, measuring sideways plus up and down. The first in the list wins a tie.</summary>
    /// <param name="from">The point to measure from.</param>
    /// <returns>The entity, or null when none is alive.</returns>
    public T? FindNearestAlive(IntVector2 from)
    {
        // A loop, not LINQ: Where and MinBy each make an iterator, and the lambda that uses from makes a delegate, on
        // every call.
        T? nearest = null;
        var nearestDistance = int.MaxValue;
        foreach (var entity in _items)
        {
            if (!entity.IsAlive())
                continue;

            var distance = entity.Position.GetManhattanDistance(from);
            if (distance >= nearestDistance)
                continue;

            nearest = entity;
            nearestDistance = distance;
        }

        return nearest;
    }

    /// <summary>Says whether a living entity touches a box.</summary>
    /// <param name="bounds">The box to test, in port pixels.</param>
    public bool HasAliveTouching(Rectangle bounds)
    {
        // A loop, not LINQ: the lambda would use bounds, so a new delegate would be made on every call.
        foreach (var entity in _items)
            if (entity.IsAlive() && entity.GetBounds().Intersects(bounds))
                return true;

        return false;
    }

    /// <summary>Finds the first entity that is alive and touches another one.</summary>
    /// <param name="toucher">The entity doing the touching, such as a laser or a player.</param>
    /// <param name="contactTest">How to tell whether two entities touch.</param>
    /// <returns>The entity, or null when no living one touches <paramref name="toucher" />.</returns>
    public T? GetFirstAliveTouching(IEntity toucher, IContactTest contactTest)
    {
        // A loop, not LINQ: a lambda would use toucher and contactTest, so a new delegate would be made on every call,
        // and this is asked for each laser and each player against each kind of robot on every tick.
        foreach (var entity in _items)
            if (entity.IsAlive() && contactTest.Touches(toucher, entity))
                return entity;

        return null;
    }

    /// <summary>Lists the entities that are alive and touch another one, in list order.</summary>
    /// <param name="toucher">The entity doing the touching, such as a player or a family member.</param>
    /// <param name="contactTest">How to tell whether two entities touch.</param>
    /// <returns>The entities. When none touches, the list is empty and nothing new is made.</returns>
    public IReadOnlyList<T> GetAliveTouching(IEntity toucher, IContactTest contactTest)
    {
        // A loop, not LINQ: a lambda would use toucher and contactTest, so a delegate and an iterator would be made on
        // every call, even when nothing touches, which is nearly always.
        List<T>? touching = null;
        foreach (var entity in _items)
            if (entity.IsAlive() && contactTest.Touches(toucher, entity))
                (touching ??= []).Add(entity);

        if (touching is null)
            return [];

        return touching;
    }

    /// <summary>Lists the entities that are alive, in list order.</summary>
    public IReadOnlyList<T> GetAlive()
    {
        // A loop, not LINQ: Where makes an iterator on every call, and a list is made only once a living entity is found.
        List<T>? alive = null;
        foreach (var entity in _items)
            if (entity.IsAlive())
                (alive ??= []).Add(entity);

        if (alive is null)
            return [];

        return alive;
    }

    /// <summary>Lists the entities that are alive and match a test, in list order.</summary>
    /// <param name="isMatch">The test, such as touching a player.</param>
    public IReadOnlyList<T> GetAlive(Func<T, bool> isMatch)
    {
        // A loop, not LINQ: LINQ would wrap isMatch in a second lambda and make an iterator, both on every call.
        List<T>? alive = null;
        foreach (var entity in _items)
            if (entity.IsAlive() && isMatch(entity))
                (alive ??= []).Add(entity);

        if (alive is null)
            return [];

        return alive;
    }

    /// <inheritdoc />
    public IEnumerable<IEntity> GetEntitiesLastFirst()
    {
        return Enumerable.Reverse(_items);
    }

    /// <summary>Goes through the list in order.</summary>
    /// <remarks>
    ///     It hands back the list's own enumerator, which is a struct, so a <c>foreach</c> over the list makes nothing. The
    ///     interface versions below have to box it, so only LINQ and code that holds the list as an interface pay for one.
    /// </remarks>
    public List<T>.Enumerator GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
