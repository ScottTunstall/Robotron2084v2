using Robotron2084.Input;

using Robotron2084.Input.Models;

namespace Robotron2084.Tests;

/// <summary>
///     Shared test double for <see cref="IPlayerInputSource" />: returns a fixed
///     <see cref="PlayerInputState" /> (default = no movement, no fire) and counts
///     polls.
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

    public int PollCount { get; private set; }

    /// <summary>What each poll returns. A test may change it between ticks.</summary>
    public PlayerInputState State { get; set; }

    public PlayerInputState Poll()
    {
        PollCount++;
        return State;
    }
}
