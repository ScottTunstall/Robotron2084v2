using Robotron2084.Tuning;

namespace Robotron2084.States;

/// <summary>
///     Marks a screen that draws in the rows most screens leave empty at the top and bottom (<see cref="HudLayout.EmptyEdgeRows" />),
///     so full screen must not cut them off.
/// </summary>
internal interface IUntrimmedState
{
}
