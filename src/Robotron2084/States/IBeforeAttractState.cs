namespace Robotron2084.States;

/// <summary>Marks a screen that is shown before the attract cycle and goes on to it by itself, without being part of it.</summary>
/// <remarks>
///     It is as silent as the attract cycle when ATTRACT MODE SOUND is off, and moving on from it to the attract cycle keeps the
///     way back to the page it was opened from. It does not have the attract cycle's keys (<see cref="IAttractState" />).
/// </remarks>
internal interface IBeforeAttractState
{
}
