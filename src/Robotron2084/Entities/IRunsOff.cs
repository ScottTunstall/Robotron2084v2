using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;

namespace Robotron2084.Entities;

/// <summary>
///     A robot or a family member that can be told to run off the screen, as everything does when the last life of an
///     EXTENDED game played one player at a time is lost (port only).
/// </summary>
public interface IRunsOff
{
    /// <summary>
    ///     Turns it to look the way given, standing still, as it looks at the dead player before running off. One that has
    ///     no way to face, such as a grunt, only stands still.
    /// </summary>
    /// <param name="way">The way to look.</param>
    void Face(Direction8 way);

    /// <summary>The box it takes up on the screen.</summary>
    Rectangle GetBounds();

    /// <summary>
    ///     Tells it to run off the screen the way given. It turns that way at once. From now on it only runs, and only
    ///     when <see cref="UpdateRunningOff" /> is called.
    /// </summary>
    /// <param name="way">The way to run.</param>
    void RunOff(Direction8 way);

    /// <summary>
    ///     Runs one <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">tick</see>: a step the way it was told,
    ///     and its walk moves on now and then. It does nothing until it is told to run off, or once it is no longer alive.
    /// </summary>
    void UpdateRunningOff();
}
