using Robotron2084.States.Models;

namespace Robotron2084.States;

/// <summary>A menu or settings page that other screens are opened from, and that the player can come back to.</summary>
public interface IMenuPage : IGameState
{
    /// <summary>Makes the page again as the player left it, with the cursor on the same row.</summary>
    /// <returns>The page, ready to show.</returns>
    IMenuPage CreateReopened();

    /// <summary>Gets which page this is. No two pages that the player would call different have the same kind.</summary>
    MenuPageKind GetKind();

    /// <summary>
    ///     Says whether the page is waiting for the player to press the input they want for a control. The page cannot be
    ///     left while it is.
    /// </summary>
    bool IsWaitingForInput()
    {
        return false;
    }
}
