using Robotron2084.Input;

using Robotron2084.Input.Models;

namespace Robotron2084.Tests;

/// <summary>
///     Shared test double for <see cref="IPlayerInputSource" />: returns a fixed
///     <see cref="PlayerInputState" /> (default = no movement, no fire).
/// </summary>
public sealed class FakeInputSource : IPlayerInputSource
{
    public FakeInputSource()
        : this(default)
    {
    }

    public FakeInputSource(PlayerInputState state)
    {
        State = state;
    }

    /// <summary>What each poll returns. A test may change it between ticks.</summary>
    public PlayerInputState State { get; set; }

    public PlayerInputState Poll()
    {
        return State;
    }
}
