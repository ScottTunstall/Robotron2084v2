using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Robotron2084.Audio.Models;
using Robotron2084.Persistence;
using Robotron2084.Tuning;

namespace Robotron2084.Audio;

/// <summary>Makes the game's two voices, each with its folders of lines and their volume settings. Port only.</summary>
public static class SpeechVoices
{
    /// <summary>Makes the voice of the general speech: the game's own, which no robot says.</summary>
    /// <param name="contentManager">The content manager that loads the built files.</param>
    /// <param name="gameSettings">The settings, whose volumes are asked for each time a line is said.</param>
    /// <exception cref="NoAudioHardwareException">The computer has no sound output.</exception>
    public static ISpeechVoice CreateGeneralVoice(ContentManager contentManager, GameSettings gameSettings)
    {
        return new SoundEffectSpeechVoice(contentManager, [GetGeneralFolder(gameSettings)]);
    }

    /// <summary>Makes the voice of the Berzerk robot and Gorf. It has the general lines too, for the GENERAL SPEECH TEST page.</summary>
    /// <param name="contentManager">The content manager that loads the built files.</param>
    /// <param name="gameSettings">The settings, whose volumes are asked for each time a line is said.</param>
    /// <exception cref="NoAudioHardwareException">The computer has no sound output.</exception>
    public static ISpeechVoice CreateRobotVoice(ContentManager contentManager, GameSettings gameSettings)
    {
        SpeechFolderParams berzerk = new(SpeechFolders.Berzerk, gameSettings.GetBerzerkSpeechVolumeShare, true);
        SpeechFolderParams gorf = new(SpeechFolders.Gorf, gameSettings.GetGorfSpeechVolumeShare, false);
        return new SoundEffectSpeechVoice(contentManager, [berzerk, gorf, GetGeneralFolder(gameSettings)]);
    }

    /// <summary>Gets the general speech's folder. Its lines are made louder than they were recorded.</summary>
    /// <param name="gameSettings">The settings, which hold its volume.</param>
    private static SpeechFolderParams GetGeneralFolder(GameSettings gameSettings)
    {
        return new SpeechFolderParams(SpeechFolders.Game, gameSettings.GetGeneralSpeechVolumeShare, true, SoundTuning.GeneralSpeechGain);
    }
}
