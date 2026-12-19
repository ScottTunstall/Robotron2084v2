namespace Robotron2084.States.Menus.Models;

/// <summary>What Enter on a row asked the screen to do.</summary>
public enum SettingsAction
{
    /// <summary>Nothing (an action row that was not set to YES).</summary>
    None,

    /// <summary>A setting was edited, so the settings are to be saved.</summary>
    SettingChanged,

    /// <summary>Play the sample of the highlighted volume, so that it can be heard (<see cref="VolumePreview" />).</summary>
    PreviewVolume,

    /// <summary>Open the GAME SETTINGS sub page.</summary>
    OpenGameSettings,

    /// <summary>Open the SOUND SETTINGS sub page.</summary>
    OpenSoundSettings,

    /// <summary>RESTORE FACTORY SETTINGS — put every setting back to the cabinet's defaults.</summary>
    RestoreFactorySettings,

    /// <summary>HIGH SCORE TABLE RESET — throw the saved high score table away.</summary>
    ResetHighScores
}
