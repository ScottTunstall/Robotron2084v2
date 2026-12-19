using Robotron2084.Session.Models;

namespace Robotron2084.States.Menus.Models;

/// <summary>A line of the menu page (<see cref="MainMenuState" />).</summary>
public enum MainMenuLine
{
    /// <summary>F1, F2 and F3: starts a game. LEFT and RIGHT pick whether it is for one player or two, and how two play.</summary>
    StartGame,

    /// <summary>Switches between the CLASSIC and EXTENDED games.</summary>
    GameStyle,

    /// <summary>Opens the DEFINE INPUTS page, where the keys, buttons and sticks are chosen.</summary>
    DefineInputs,

    /// <summary>Opens the GAME ADJUSTMENT page.</summary>
    Settings,

    /// <summary>F10: opens the DEVELOPER TOOLS page.</summary>
    DeveloperTools
}
