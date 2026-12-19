using Robotron2084.Persistence;

namespace Robotron2084.States.Menus.Models;

/// <summary>The GAME ADJUSTMENT page and the sub pages opened from it.</summary>
public enum SettingsPage
{
    /// <summary>The links to the sub pages and the action rows.</summary>
    GameAdjustment,

    /// <summary>The arcade's gameplay rows and the switches for BOZO MODE and the arcade's bugs.</summary>
    GameSettings,

    /// <summary>The volumes of the game's effects and speech, and the attract sound switch.</summary>
    SoundSettings
}
