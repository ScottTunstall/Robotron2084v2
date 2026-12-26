using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.States.Menus.Models;

using static Robotron2084.Audio.Models.BerzerkWord;

namespace Robotron2084.States.Menus;

/// <summary>Lets a volume on the SOUND SETTINGS page be heard, by playing a sample of what it controls. Port only.</summary>
/// <remarks>
///     The sample replaces the one before it, speech or sound, so that presses in quick succession do not pile up. It also
///     matters for what is heard: the sounds are turned down while the speech is talking.
/// </remarks>
public static class VolumePreview
{
    /// <summary>
    ///     Plays a row's sample: the Berzerk robot's "INTRUDER ALERT INTRUDER ALERT", Gorf's "LONG LIVE GORF", the general speech's
    ///     "DENIED", or one of the game's sounds, picked at random, for the master volume and the game effects volume.
    /// </summary>
    /// <param name="volumeRow">The volume's row.</param>
    /// <param name="random">Picks the game's sound.</param>
    /// <exception cref="ArgumentOutOfRangeException">The row is not a volume.</exception>
    public static void Play(SettingsRow volumeRow, Random random)
    {
        Speech.Stop();
        Sound.StopRobotronSounds();

        switch (volumeRow)
        {
            case SettingsRow.MasterVolume:
            case SettingsRow.EffectsVolume:
                Sound.PlayVolumePreview(random);
                break;

            case SettingsRow.BerzerkSpeechVolume:
                Speech.SayBerzerk(Intruder, Alert, Pause, Intruder, Alert);
                break;

            case SettingsRow.GorfSpeechVolume:
                Speech.SayGorf(GorfLine.LongLiveGorf);
                break;

            case SettingsRow.GeneralSpeechVolume:
                Speech.SayGeneral(GeneralLine.Denied);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(volumeRow), volumeRow, "Not a volume.");
        }
    }
}
