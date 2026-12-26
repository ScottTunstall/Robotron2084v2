using Robotron2084.Session.Models;
using Robotron2084.Waves;

namespace Robotron2084.States.Menus.Models;

/// <summary>One row of the GAME ADJUSTMENT page or of one of its sub pages.</summary>
public enum SettingsRow
{
    /// <summary>EXTRA MAN EVERY.</summary>
    ExtraLife,

    /// <summary>TURNS PER PLAYER.</summary>
    Turns,

    /// <summary>DIFFICULTY OF PLAY.</summary>
    Difficulty,

    /// <summary>ATTRACT MODE SOUND (port only).</summary>
    AttractSound,

    /// <summary>The link to the GAME SETTINGS sub page.</summary>
    GameSettingsPage,

    /// <summary>The link to the SOUND SETTINGS sub page.</summary>
    SoundSettingsPage,

    /// <summary>RESTORE FACTORY SETTINGS, an action row.</summary>
    RestoreFactory,

    /// <summary>HIGH SCORE TABLE RESET, an action row.</summary>
    HighScoreReset,

    /// <summary>BOZO MODE (port-only switch).</summary>
    BozoMode,

    /// <summary>BRAINS CHASE MIKEY BUG (port-only switch).</summary>
    BrainsChaseMikeyBug,

    /// <summary>TANK SHELL BUG (port-only switch).</summary>
    TankShellBug,

    /// <summary>MASTER VOLUME (port only), which the other volumes are shares of.</summary>
    MasterVolume,

    /// <summary>GAME EFFECTS VOLUME (port only).</summary>
    EffectsVolume,

    /// <summary>BERZERK SPEECH VOLUME (port only).</summary>
    BerzerkSpeechVolume,

    /// <summary>GORF SPEECH VOLUME (port only).</summary>
    GorfSpeechVolume,

    /// <summary>GENERAL SPEECH VOLUME (port only).</summary>
    GeneralSpeechVolume,

    /// <summary>PLAYER PROG CHANCE (port only), from NEVER to ALWAYS.</summary>
    PlayerProgChance
}
