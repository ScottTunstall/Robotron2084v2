namespace Robotron2084.States.Models;

/// <summary>Which of the menu and settings pages a page is.</summary>
public enum MenuPageKind
{
    /// <summary>The page where a game is chosen and started.</summary>
    MainMenu,

    /// <summary>The page that leads to the two settings pages.</summary>
    GameAdjustment,

    /// <summary>The settings that change how a game plays.</summary>
    GameSettings,

    /// <summary>The volumes and the attract sound switch.</summary>
    SoundSettings,

    /// <summary>The page where the players choose their controls.</summary>
    DefineInputs,

    /// <summary>The list of every screen in the game.</summary>
    DeveloperTools
}
