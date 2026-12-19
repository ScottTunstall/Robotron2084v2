using Robotron2084.Level.Collisions;

namespace Robotron2084.Entities.Collisions.Models;

/// <summary>
///     What a collision check found: two things touching, and which things. It says what happened and nothing about
///     what to do.
/// </summary>
/// <remarks>
///     The field decides what each result means for the game, through <see cref="CollisionResponder" />. A check never
///     changes the field, so how the field responds can change without touching a check, and a check can be tested by
///     looking at what it reports.
/// </remarks>
internal abstract record CollisionResult;
