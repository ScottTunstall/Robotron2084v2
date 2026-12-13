using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core.Models;
using Robotron2084.Level;
using Robotron2084.Level.Collisions;

namespace Robotron2084.Entities.Collections;

/// <summary>
///     A list of entities that can update them, draw them and clear out the dead ones, whatever kind of entity it
///     holds.
/// </summary>
/// <remarks>
///     A list of one kind can be used as a list of any entity (an <c>IEntityList&lt;Grunt&gt;</c> is an
///     <c>IEntityList&lt;IEntity&gt;</c>), so lists of different kinds can be held and walked together.
/// </remarks>
/// <typeparam name="T">The kind of entity the list holds.</typeparam>
public interface IEntityList<out T>
    where T : class, IEntity
{
    /// <summary>Every entity in the list, whatever kind it is.</summary>
    IEnumerable<IEntity> PlayfieldEntities { get; }

    /// <summary>
    ///     Moves every entity in the list on by one
    ///     <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.
    /// </summary>
    /// <param name="gameTime">The game's own clock for this <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>.</param>
    /// <param name="playField">The playfield the entities are on.</param>
    void UpdateAll(GameTime gameTime, PlayField playField);

    /// <summary>Draws the entities, in the order they are in the list.</summary>
    /// <param name="spriteBatch">What the entities are drawn with.</param>
    /// <param name="playField">The playfield the entities are on.</param>
    void DrawAll(SpriteBatch spriteBatch, PlayField playField);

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
    /// <param name="contactTest">How to tell whether two entities touch.</param>
    /// <returns>The entity, or null when no living one touches <paramref name="toucher" />.</returns>
    T? GetFirstAliveTouching(IEntity toucher, IContactTest contactTest);

    /// <summary>Lists the entities that are alive and touch another one, in list order.</summary>
    /// <param name="toucher">The entity doing the touching, such as a player.</param>
    /// <param name="contactTest">How to tell whether two entities touch.</param>
    IReadOnlyList<T> GetAliveTouching(IEntity toucher, IContactTest contactTest);

    /// <summary>Lists the entities from the last one added to the first.</summary>
    IEnumerable<IEntity> GetEntitiesLastFirst();
}
