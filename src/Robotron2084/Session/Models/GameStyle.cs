namespace Robotron2084.Session.Models;

/// <summary>Which game is played: the arcade's own, or the port's with the author's changes.</summary>
/// <remarks>Port only: the arcade has one game.</remarks>
public enum GameStyle
{
    /// <summary>The arcade's game exactly, except that two players can also play at the same time.</summary>
    Classic,

    /// <summary>The game with the author's own changes, which are port-only. See the notes for how it differs from <see cref="Classic" />.</summary>
    Extended
}
