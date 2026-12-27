using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Enemies.Progs;

namespace Robotron2084.Entities;

/// <summary>
///     Something a brain can catch and turn into a prog: a family member, or, in a two-player simultaneous game, a player
///     (port only, notes §158).
/// </summary>
/// <remarks>
///     The brain holds it beside itself and shakes it until the reprogramming is over (<see cref="Brain" />). However the
///     hold ends, the victim is gone from the field: it has become a prog, or it was lost when the brain was shot.
/// </remarks>
internal interface IBrainVictim
{
    /// <summary>Where its top-left corner is on the screen.</summary>
    IntVector2 Position { get; }

    /// <summary>The brain has caught it: it stops and is held.</summary>
    void BeginReprogramming();

    /// <summary>Makes the prog it turns into, where it stands and with its look.</summary>
    /// <param name="entityParams">What the prog shares with the rest of the game.</param>
    Prog CreateProg(EntityParams entityParams);

    /// <summary>The hold is over, however it ended. The victim is gone from the field.</summary>
    void FinishReprogramming();

    /// <summary>The box it takes up on the screen.</summary>
    Rectangle GetBounds();

    /// <summary>Puts it where the brain holds it.</summary>
    /// <param name="position">Where its top-left corner goes.</param>
    void MoveTo(IntVector2 position);
}
